#!/usr/bin/env bash
set -euo pipefail

ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
mkdir -p "$TMP/bin"
export STATE="$TMP/state" TRACE="$TMP/trace"

cat >"$TMP/bin/docker" <<'DOCKER'
#!/usr/bin/env bash
printf 'docker %s\n' "$*" >>"$TRACE"
case "$1" in
  run) echo fake-container ;;
  port) echo 127.0.0.1:45678 ;;
  logs) echo fake docker log ;;
  exec)
    if [[ ${EXEC_FAIL:-0} == 1 ]]; then exit 1; fi
    echo "${FAKE_UID:-1654}"
    ;;
  stop) exit 0 ;;
  inspect) echo "${FAKE_EXIT_CODE:-0}" ;;
  rm) exit 0 ;;
  *) exit 2 ;;
esac
DOCKER

cat >"$TMP/bin/curl" <<'CURL'
#!/usr/bin/env bash
printf 'curl %s\n' "$*" >>"$TRACE"
output=''
url=${!#}
data=''
while (($#)); do
  if [[ $1 == -o ]]; then output=$2; shift 2; elif [[ $1 == --data-urlencode ]]; then data+="$2&"; shift 2; else shift; fi
done
if [[ $url != */ && $url != */FrontController ]]; then exit 1; fi
if [[ $url == */ ]]; then
  printf '<title>Reversi</title>' >"$output"
elif [[ $data == *func=setSetting* ]]; then
  if [[ ${BAD_RESPONSE:-0} == 1 ]]; then
    printf '{"auth":"[FAIL]"}' >"$output"
  else
    printf '{"auth":"[SUCCESS]"}' >"$output"
  fi
elif [[ $data == *func=reversiPlay* ]]; then
  printf '{"auth":"[SUCCESS]","callbacks":{"funcs":[{"func":"DrawSingle","param1":"2","param2":"4","param3":"1"},{"func":"DrawSingle","param1":"3","param2":"4","param3":"1"}]}}' >"$output"
else
  exit 1
fi
echo 200
CURL
chmod +x "$TMP/bin/docker" "$TMP/bin/curl"

PATH="$TMP/bin:$PATH" bash "$ROOT/scripts/smoke-image.sh" sample-image >"$TMP/out"
grep -q '^smoke-image: ok$' "$TMP/out"
grep -q 'docker run -d -p 127.0.0.1::10000 -e PORT=10000 sample-image' "$TRACE"
grep -q 'docker exec fake-container id -u' "$TRACE"
[[ $(grep -c 'docker rm -f fake-container' "$TRACE") == 1 ]]
grep -q 'http://127.0.0.1:45678/FrontController' "$TRACE"
grep -q -- '--data-urlencode para={"mMode": 1, "mPlayer": 1}' "$TRACE"
grep -q -- '--data-urlencode func=setSetting' "$TRACE"
grep -q -- '--data-urlencode func=reversiPlay' "$TRACE"
rc=0
PATH="$TMP/bin:$PATH" BAD_RESPONSE=1 bash "$ROOT/scripts/smoke-image.sh" sample-image >"$TMP/failure-out" 2>&1 || rc=$?
[[ $rc == 1 ]]
grep -q '^fake docker log$' "$TMP/failure-out"
[[ $(grep -c 'docker rm -f fake-container' "$TRACE") == 2 ]]
rc=0
PATH="$TMP/bin:$PATH" FAKE_UID=0 bash "$ROOT/scripts/smoke-image.sh" sample-image >"$TMP/root-out" 2>&1 || rc=$?
[[ $rc == 1 ]]
grep -q 'smoke-image: container runs as root' "$TMP/root-out"
[[ $(grep -c 'docker rm -f fake-container' "$TRACE") == 3 ]]
rc=0
PATH="$TMP/bin:$PATH" EXEC_FAIL=1 bash "$ROOT/scripts/smoke-image.sh" sample-image >"$TMP/exec-failure-out" 2>&1 || rc=$?
[[ $rc == 1 ]]
grep -q 'smoke-image: could not determine container user ID' "$TMP/exec-failure-out"
[[ $(grep -c 'docker rm -f fake-container' "$TRACE") == 4 ]]
rc=0
PATH="$TMP/bin:$PATH" FAKE_EXIT_CODE=137 bash "$ROOT/scripts/smoke-image.sh" sample-image >"$TMP/stop-out" 2>&1 || rc=$?
[[ $rc == 1 ]]
grep -q 'smoke-image: server did not stop cleanly: exit code 137' "$TMP/stop-out"
[[ $(grep -c 'docker rm -f fake-container' "$TRACE") == 5 ]]
echo 'smoke-image: test ok'
