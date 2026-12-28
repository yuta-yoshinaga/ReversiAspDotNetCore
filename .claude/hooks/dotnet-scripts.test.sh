#!/usr/bin/env bash
set -euo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/bin"
cat > "$tmp/bin/docker" <<'SH'
#!/usr/bin/env bash
printf '%s\n' "$@" > "$FAKE_DOCKER_ARGS"
exit "${FAKE_DOCKER_STATUS:-0}"
SH
cat > "$tmp/bin/dotnet" <<'SH'
#!/usr/bin/env bash
results=
while (($#)); do
  if [[ $1 == --results-directory ]]; then results=$2; shift 2; else shift; fi
done
case ${FAKE_DOTNET_MODE:-ok} in
  no-trx) exit 0 ;;
  command-fail) exit 17 ;;
  failed) mkdir -p "$results"; cat > "$results/run.trx" <<'XML'
<TestRun><ResultSummary><Counters total="2" executed="2" passed="1" failed="1" /></ResultSummary></TestRun>
XML
    exit 0 ;;
  ok) mkdir -p "$results"; cat > "$results/run.trx" <<'XML'
<TestRun><ResultSummary><Counters total="2" executed="2" passed="2" failed="0" /></ResultSummary></TestRun>
XML
    exit 0 ;;
esac
SH
chmod +x "$tmp/bin/dotnet" "$tmp/bin/docker"
export PATH="$tmp/bin:$PATH"
if FAKE_DOTNET_MODE=no-trx bash "$root/scripts/test.sh" >"$tmp/out" 2>&1; then echo 'test.sh accepted missing TRX' >&2; exit 1; fi
if FAKE_DOTNET_MODE=failed bash "$root/scripts/test.sh" >"$tmp/out" 2>&1; then echo 'test.sh accepted failed tests' >&2; exit 1; fi
set +e
FAKE_DOTNET_MODE=command-fail bash "$root/scripts/test.sh" >"$tmp/out" 2>&1
status=$?
set -e
[[ $status == 17 ]]
FAKE_DOTNET_MODE=ok bash "$root/scripts/test.sh" >"$tmp/out"
grep -q '^tests: 2 passed$' "$tmp/out"
FAKE_DOTNET_MODE=ok TEST_RESULTS_DIR="$tmp/persist" bash "$root/scripts/test.sh" >/dev/null
[[ -f $tmp/persist/run.trx ]]
# The default per-run result directory is removed after the command.
FAKE_DOTNET_MODE=ok bash "$root/scripts/test.sh" >/dev/null
[[ -z $(find "$root/TestResults" -maxdepth 1 -name 'run.*' -print -quit 2>/dev/null) ]]
# The Docker fallback uses the pinned default image, same-path mount, current workdir,
# uid/gid, and persistent cache; preserve Docker's exit code.
rm "$tmp/bin/dotnet"
export FAKE_DOCKER_ARGS="$tmp/docker.args"
set +e
FAKE_DOCKER_STATUS=23 XDG_CACHE_HOME="$tmp/cache" bash "$root/scripts/dotnet.sh" build >"$tmp/out" 2>&1
status=$?
set -e
if [[ $status != 23 ]]; then cat "$tmp/out" >&2; fi
[[ $status == 23 ]]
grep -Fxq 'mcr.microsoft.com/dotnet/sdk:3.1' "$tmp/docker.args"
grep -Fxq -- '--init' "$tmp/docker.args"
grep -Fxq -- '--user' "$tmp/docker.args"
grep -Fxq -- "$(pwd -P):$(pwd -P):rw" "$tmp/docker.args"
grep -Fxq "$(pwd -P)" "$tmp/docker.args"
