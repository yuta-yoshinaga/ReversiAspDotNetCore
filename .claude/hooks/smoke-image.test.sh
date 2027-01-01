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
headers=''
url=${!#}
data=''
while (($#)); do
  if [[ $1 == -o ]]; then output=$2; shift 2; elif [[ $1 == -D ]]; then headers=$2; shift 2; elif [[ $1 == --data-urlencode ]]; then data+="$2&"; shift 2; else shift; fi
done
if [[ $url == */version ]]; then
  printf 'HTTP/1.1 200 OK\r\nContent-Type: text/plain; charset=utf-8\r\nCache-Control: no-store\r\n' >"$headers"
  echo "${FAKE_VERSION:-0123456789abcdef0123456789abcdef01234567}" >"$output"
  exit 0
fi
if [[ $url != */ && $url != */FrontController ]]; then exit 1; fi
if [[ $url == */ ]]; then
  printf '<title>Reversi</title>' >"$output"
elif [[ $data == *func=setSetting* ]]; then
  if [[ -n $headers ]]; then
    {
      echo 'HTTP/1.1 200 OK'
      if [[ ${BAD_SECURE:-0} == 0 ]]; then
        echo 'Set-Cookie: .AspNetCore.Session=fake; path=/; secure'
        echo 'Set-Cookie: reversi-game=fake; path=/; secure'
      else
        echo 'Set-Cookie: .AspNetCore.Session=fake; path=/'
        echo 'Set-Cookie: reversi-game=fake; path=/'
      fi
      if [[ ${BAD_HEADERS:-0} == 0 ]]; then
        echo 'X-Content-Type-Options: nosniff'
        echo 'Referrer-Policy: same-origin'
      fi
    } >"$headers"
    printf '{"auth":"[SUCCESS]"}' >"$output"
  elif [[ ${BAD_RESPONSE:-0} == 1 ]]; then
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
grep -q 'docker run -d -p 127.0.0.1::10000 -e PORT=10000 -e RENDER_GIT_COMMIT=0123456789abcdef0123456789abcdef01234567 sample-image' "$TRACE"
grep -q 'docker exec fake-container id -u' "$TRACE"
[[ $(grep -c 'docker rm -f fake-container' "$TRACE") == 1 ]]
grep -q 'http://127.0.0.1:45678/FrontController' "$TRACE"
grep -q -- '--data-urlencode para={"mMode": 1, "mPlayer": 1}' "$TRACE"
grep -q -- '--data-urlencode func=setSetting' "$TRACE"
grep -q -- '-H X-Forwarded-Proto: https' "$TRACE"
grep -q -- '-D ' "$TRACE"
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
rc=0
PATH="$TMP/bin:$PATH" BAD_SECURE=1 bash "$ROOT/scripts/smoke-image.sh" sample-image >"$TMP/secure-failure-out" 2>&1 || rc=$?
[[ $rc == 1 ]]
grep -q 'Set-Cookie is missing secure' "$TMP/secure-failure-out"
[[ $(grep -c 'docker rm -f fake-container' "$TRACE") == 6 ]]
rc=0
PATH="$TMP/bin:$PATH" BAD_HEADERS=1 bash "$ROOT/scripts/smoke-image.sh" sample-image >"$TMP/header-failure-out" 2>&1 || rc=$?
[[ $rc == 1 ]]
grep -q 'X-Content-Type-Options: nosniff is missing' "$TMP/header-failure-out"
[[ $(grep -c 'docker rm -f fake-container' "$TRACE") == 7 ]]
rc=0
PATH="$TMP/bin:$PATH" FAKE_VERSION=unknown bash "$ROOT/scripts/smoke-image.sh" sample-image >"$TMP/version-failure-out" 2>&1 || rc=$?
[[ $rc == 1 ]]
grep -q '/version did not receive RENDER_GIT_COMMIT' "$TMP/version-failure-out"
echo 'smoke-image: test ok'
