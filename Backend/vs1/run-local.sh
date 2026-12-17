#!/usr/bin/env bash
# Run only in a fresh disposable directory. Never link or use a hosted project.
set -euo pipefail
source_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
case "${1:-}" in ""|--race|--serve|--serve-smoke|--serve-pve|--battle-e2e|--pve-e2e|--p1-e2e|--care-e2e) ;; *) echo "Usage: run-local.sh [--race|--serve|--serve-smoke|--serve-pve|--battle-e2e|--pve-e2e|--p1-e2e|--care-e2e]" >&2; exit 2;; esac
[[ $# -le 1 ]] || exit 2
command -v supabase >/dev/null || { echo 'Install Supabase CLI first.' >&2; exit 1; }
command -v docker >/dev/null || { echo 'Docker is required.' >&2; exit 1; }
supabase --version
docker info >/dev/null
work="$(mktemp -d "${TMPDIR:-/tmp}/dravio-vs1.XXXXXXXX")"
network=""
started=0
network_created=0
cleanup() {
  if (( started )); then (cd "$work" && supabase stop --no-backup) || true; fi
  if (( network_created )); then docker network rm "$network" >/dev/null 2>&1 || true; fi
  rm -rf -- "$work"
}
trap cleanup EXIT
unset SUPABASE_ACCESS_TOKEN SUPABASE_DB_PASSWORD SUPABASE_PROJECT_ID
cd "$work"
work="$(pwd -P)"
chmod 700 "$work"
: > .dravio-vs1-disposable
export DRAVIO_VS1_DISPOSABLE="$work"
supabase init
# pg_prove discovers the CLI's project-scoped network by name.
project_id="$(sed -n 's/^project_id = "\([^"]*\)"$/\1/p' supabase/config.toml)"
[[ "$project_id" =~ ^[a-zA-Z0-9._-]+$ ]] || { echo 'Unexpected local project ID.' >&2; exit 1; }
network="supabase_network_$project_id"
# CLI allocates the real migration name. No synthetic timestamps or remote migration history.
supabase migration new --help >/dev/null
supabase migration new vs1_foundation
shopt -s nullglob
migrations=(supabase/migrations/*_vs1_foundation.sql)
[[ ${#migrations[@]} == 1 ]] || { echo 'Expected exactly one CLI-created migration.' >&2; exit 1; }
cat "$source_dir/schema/001_foundation.sql" "$source_dir/schema/002_sessions.sql" "$source_dir/schema/003_sync_commands.sql" "$source_dir/schema/004_wallet.sql" "$source_dir/schema/005_read_projection.sql" "$source_dir/schema/006_early_tutorial.sql" "$source_dir/schema/007_tutorial_egg.sql" "$source_dir/schema/008_tutorial_hatch.sql" "$source_dir/schema/009_tutorial_farm.sql" "$source_dir/schema/010_local_read_adapter.sql" > "${migrations[0]}"
node "$source_dir/lib/founder-rules.mjs" >> "${migrations[0]}"
cat "$source_dir/schema/011_local_build.sql" >> "${migrations[0]}"
cat "$source_dir/schema/012_local_inventory.sql" >> "${migrations[0]}"
node "$source_dir/lib/tutorial-farm-rules.mjs" >> "${migrations[0]}"
node "$source_dir/lib/founder-catchup-migration.mjs" >> "${migrations[0]}"
node "$source_dir/lib/manual-care-migration.mjs" >> "${migrations[0]}"
cat "$source_dir/schema/014_quest_progress.sql" >> "${migrations[0]}"
cat "$source_dir/schema/014_collect_all.sql" >> "${migrations[0]}"
cat "$source_dir/schema/015_reward_hatchery.sql" >> "${migrations[0]}"
node "$source_dir/lib/hatchery-rules.mjs" >> "${migrations[0]}"
mkdir -p supabase/tests/database
cp "$source_dir/tests/foundation.test.sql" "$source_dir/tests/sessions.test.sql" "$source_dir/tests/sync-commands.test.sql" "$source_dir/tests/wallet.test.sql" "$source_dir/tests/read-projection.test.sql" "$source_dir/tests/early-tutorial.test.sql" supabase/tests/database/
# Exercise the operator SQL inside the rollback-only completed tutorial.
probe="$work/renew-probe.sql"
cat > "$probe" <<'SQL'
savepoint renewal_test;
create temp table before_dragon as select * from game.local_starter_dragons;
update game.local_tutorial set fixture_region_until=clock_timestamp()-interval '1 minute';
SQL
cat "$source_dir/dev/renew.sql" >> "$probe"
cat >> "$probe" <<'SQL'
do $$begin
 if not exists(select from game.local_tutorial where completed=11 and fixture_region_until>clock_timestamp()
   and fixture_region_until<=clock_timestamp()+interval '2 hours')
   or exists(select * from before_dragon except select * from game.local_starter_dragons)
 then raise exception 'Renewal changed history or failed'; end if;
end$$;
rollback to renewal_test;
SQL
node "$source_dir/tests/build-settlement-probe.mjs" >> "$probe"
cat "$source_dir/tests/hatchery-probe.sql" >> "$probe"
sed "/'all eleven steps'/r $probe" "$source_dir/tests/early-tutorial.test.sql" > supabase/tests/database/early-tutorial.test.sql
docker network create -o com.docker.network.bridge.host_binding_ipv4=127.0.0.1 "$network" >/dev/null
network_created=1
supabase start --help >/dev/null
started=1
supabase start --network-id "$network" >/dev/null
supabase test db --help >/dev/null
supabase test db
supabase db lint --help >/dev/null
supabase db lint --local --level warning --fail-on warning
node "$source_dir/tests/fixture-doctor-local.mjs" "$work" "supabase_db_$project_id"
if [[ "${1:-}" == "--race" ]]; then
  command -v psql >/dev/null || { echo 'psql is required for race tests.' >&2; exit 1; }
  node "$source_dir/tests/race-local.mjs"
  node "$source_dir/tests/auth-local.mjs"
  node "$source_dir/tests/hatch-race-local.mjs"
  node "$source_dir/tests/tutorial-http-local.mjs"
  node "$source_dir/tests/hatchery-http-local.mjs"
  node "$source_dir/tests/restore-local.mjs"
  node "$source_dir/dev/serve-local.mjs" --smoke
elif [[ "${1:-}" == "--p1-e2e" ]]; then
  command -v psql >/dev/null || { echo 'psql is required for P1 integration tests.' >&2; exit 1; }
  command -v dotnet >/dev/null || { echo '.NET 8 is required for P1 integration tests.' >&2; exit 1; }
  node "$source_dir/tests/p1-http-csharp-local.mjs"
  node "$source_dir/../../Client/Integration/TutorialE2E/orchestrate-care.mjs"
elif [[ "${1:-}" == "--care-e2e" ]]; then
  command -v psql >/dev/null || { echo 'psql is required for manual-care integration tests.' >&2; exit 1; }
  command -v dotnet >/dev/null || { echo '.NET 8 is required for manual-care integration tests.' >&2; exit 1; }
  node "$source_dir/../../Client/Integration/TutorialE2E/orchestrate-care.mjs"
elif [[ "${1:-}" == "--battle-e2e" ]]; then
  # Keep VS1's exact foundation-table assertion intact. Install the extra
  # private battle fixture only AFTER baseline DB tests and lint pass.
  supabase migration new vs2_battle_lifecycle_fixture
  battle_migrations=(supabase/migrations/*_vs2_battle_lifecycle_fixture.sql)
  [[ ${#battle_migrations[@]} == 1 ]] || exit 1
  cat "$source_dir/../vs2/schema/battle-fixture.sql" "$source_dir/../vs2/schema/battle-http-fixture.sql" > "${battle_migrations[0]}"
  supabase migration up --local
  supabase db lint --local --level warning --fail-on warning
  node "$source_dir/../vs2/tests/battle-http-csharp-local.mjs"
elif [[ "${1:-}" == "--pve-e2e" || "${1:-}" == "--serve-pve" ]]; then
  # ENGINE_V1 PvE over loopback HTTP. Install the private VS2 battle and Stage 2
  # schema only AFTER baseline DB tests and lint pass, exactly as run-local-db.sh.
  command -v psql >/dev/null || { echo 'psql is required for PvE.' >&2; exit 1; }
  supabase migration new vs2_pve_engine
  pve_migrations=(supabase/migrations/*_vs2_pve_engine.sql)
  [[ ${#pve_migrations[@]} == 1 ]] || exit 1
  cat "$source_dir/../vs2/schema/battle-fixture.sql" "$source_dir/../vs2/schema/stage2.sql" > "${pve_migrations[0]}"
  node "$source_dir/../vs2/lib/stage2-rules.mjs" >> "${pve_migrations[0]}"
  supabase migration up --local
  supabase db lint --local --level warning --fail-on warning
  if [[ "$1" == "--pve-e2e" ]]; then
    node "$source_dir/../vs2/tests/pve-http-local.mjs"
    node "$source_dir/tests/hatchery-http-local.mjs"
  else
    node "$source_dir/dev/serve-local.mjs" --pve
  fi
elif [[ "${1:-}" == "--serve" || "${1:-}" == "--serve-smoke" ]]; then
  command -v psql >/dev/null || { echo "psql is required for the local Editor bridge." >&2; exit 1; }
  if [[ "$1" == "--serve-smoke" ]]; then
    node "$source_dir/dev/serve-local.mjs" --smoke
  else
    node "$source_dir/dev/serve-local.mjs"
  fi
fi
