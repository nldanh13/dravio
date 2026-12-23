#!/usr/bin/env bash
# Only disposable CI/local integration. No hosted database or project link.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
expected=0248e89c962e054d8454487ab996561ae792c191
backend="$(cd -- "${1:?pass separate checkout of pinned backend}" && pwd)"
[[ "$(git -C "$backend" rev-parse HEAD)" == "$expected" ]] || { echo 'Wrong backend commit' >&2; exit 1; }
export DRAVIO_E2E_DLL="$here/bin/Release/net8.0/TutorialE2E.dll"
[[ -f "$DRAVIO_E2E_DLL" ]] || { echo 'Build TutorialE2E Release first' >&2; exit 1; }
archive="$(mktemp -d "${TMPDIR:-/tmp}/dravio-client-e2e.XXXXXXXX")"
trap 'rm -rf -- "$archive"' EXIT
# Exact git archive, never edit the backend checkout or original PR.
git -C "$backend" archive "$expected" | tar -xf - -C "$archive"
node "$here/../Conformance/wire-oracle.mjs" "$archive"
cp "$here/orchestrate.mjs" "$archive/Backend/vs1/tests/csharp-tutorial-local.mjs"
# The pinned runner owns its disposable local project and cleanup trap. Append
# only the test hook to the archive copy; no new migration or grant.
printf '\nnode "$source_dir/tests/csharp-tutorial-local.mjs"\n' >> "$archive/Backend/vs1/run-local.sh"
bash "$archive/Backend/vs1/run-local.sh"
