#!/usr/bin/env bash
# A fresh disposable Supabase stack only. No project linking or hosted DB.
set -euo pipefail
source_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
command -v supabase >/dev/null || { echo 'Supabase CLI required' >&2; exit 1; }
command -v docker >/dev/null || { echo 'Docker required' >&2; exit 1; }
supabase --version
docker info >/dev/null
work="$(mktemp -d "${TMPDIR:-/tmp}/dravio-vs2.XXXXXXXX")"
started=0
network_created=0
network=""
cleanup(){
 if (( started )); then (cd "$work" && supabase stop --no-backup) || true; fi
 if (( network_created )); then docker network rm "$network" >/dev/null 2>&1 || true; fi
 rm -rf -- "$work"
}
trap cleanup EXIT
unset SUPABASE_ACCESS_TOKEN SUPABASE_DB_PASSWORD SUPABASE_PROJECT_ID
cd "$work"
supabase init
project_id="$(sed -n 's/^project_id = "\([^"]*\)"$/\1/p' supabase/config.toml)"
[[ "$project_id" =~ ^[a-zA-Z0-9._-]+$ ]] || exit 1
network="supabase_network_$project_id"
supabase migration new --help >/dev/null
supabase migration new vs2_battle_fixture
shopt -s nullglob
migrations=(supabase/migrations/*_vs2_battle_fixture.sql)
[[ ${#migrations[@]} == 1 ]] || exit 1
cat "$source_dir/../vs1/schema/001_foundation.sql" "$source_dir/../vs1/schema/002_sessions.sql" "$source_dir/../vs1/schema/003_sync_commands.sql" "$source_dir/../vs1/schema/004_wallet.sql" "$source_dir/../vs1/schema/005_read_projection.sql" "$source_dir/../vs1/schema/006_early_tutorial.sql" "$source_dir/../vs1/schema/007_tutorial_egg.sql" "$source_dir/../vs1/schema/008_tutorial_hatch.sql" "$source_dir/../vs1/schema/009_tutorial_farm.sql" "$source_dir/../vs1/schema/010_local_read_adapter.sql" > "${migrations[0]}"
node "$source_dir/../vs1/lib/founder-rules.mjs" >> "${migrations[0]}"
cat "$source_dir/../vs1/schema/011_local_build.sql" >> "${migrations[0]}"
cat "$source_dir/../vs1/schema/012_local_inventory.sql" >> "${migrations[0]}"
node "$source_dir/../vs1/lib/tutorial-farm-rules.mjs" >> "${migrations[0]}"
node "$source_dir/../vs1/lib/founder-catchup-migration.mjs" >> "${migrations[0]}"
node "$source_dir/../vs1/lib/manual-care-migration.mjs" >> "${migrations[0]}"
cat "$source_dir/schema/battle-fixture.sql" "$source_dir/schema/stage2.sql" >> "${migrations[0]}"
node "$source_dir/lib/stage2-rules.mjs" >> "${migrations[0]}"
mkdir -p supabase/tests/database
cp "$source_dir/tests/battle-db.test.sql" supabase/tests/database/
docker network create -o com.docker.network.bridge.host_binding_ipv4=127.0.0.1 "$network" >/dev/null
network_created=1
supabase start --help >/dev/null
started=1
supabase start --network-id "$network" >/dev/null
supabase test db --help >/dev/null
supabase test db
supabase db lint --help >/dev/null
supabase db lint --local --level warning --fail-on warning
# Run actual concurrent psql clients only after the private-schema pgTAP/lint suite.
command -v node >/dev/null || { echo 'Node 22 required for race tests' >&2; exit 1; }
command -v psql >/dev/null || { echo 'psql required for race tests' >&2; exit 1; }
DRAVIO_VS2_DISPOSABLE="$work" node "$source_dir/tests/battle-race-local.mjs"
DRAVIO_VS2_DISPOSABLE="$work" node "$source_dir/tests/stage2-local.mjs"
