#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 1 ]]; then
  echo 'usage: smoke-image.sh <image>' >&2
  exit 2
fi

image=$1
container=''
tmp=$(mktemp -d)
cleanup() {
  if [[ -n $container ]]; then
    docker rm -f "$container" >/dev/null 2>&1 || true
  fi
  rm -rf "$tmp"
}
fail() {
  echo "smoke-image: $*" >&2
  if [[ -n $container ]]; then
    docker logs "$container" >&2 || true
  fi
  exit 1
}
trap cleanup EXIT

version=0123456789abcdef0123456789abcdef01234567
container=$(docker run -d -p 127.0.0.1::10000 -e PORT=10000 -e RENDER_GIT_COMMIT="$version" "$image") || fail 'docker run failed'
published=$(docker port "$container" 10000/tcp) || fail 'could not find published port'
port=${published##*:}
url="http://127.0.0.1:$port"
ready=0
for ((attempt = 0; attempt < 30; attempt++)); do
  status=$(curl -sS -o "$tmp/home" -w '%{http_code}' "$url/" 2>/dev/null || true)
  if [[ $status == 200 ]]; then
    ready=1
    break
  fi
  sleep 1
done
[[ $ready == 1 ]] || fail 'server did not return HTTP 200 within 30 seconds'
curl -fsS -D "$tmp/version-headers" -o "$tmp/version" "$url/version" || fail '/version request failed'
[[ $(cat "$tmp/version") == "$version" ]] || fail '/version did not receive RENDER_GIT_COMMIT'
grep -qi '^content-type: text/plain; charset=utf-8' "$tmp/version-headers" || fail '/version content type is not text/plain; charset=utf-8'
grep -qi '^cache-control: no-store' "$tmp/version-headers" || fail '/version is not no-store'
! grep -qi '^set-cookie:' "$tmp/version-headers" || fail '/version set a cookie'
uid=$(docker exec "$container" id -u) || fail 'could not determine container user ID'
[[ -n $uid ]] || fail 'container user ID is empty'
[[ $uid != 0 ]] || fail 'container runs as root'
if ! python3 -I - "$tmp/home" <<'PY'
from pathlib import Path
import sys

if "reversi" not in Path(sys.argv[1]).read_text(errors="replace").lower():
    raise SystemExit("home page does not contain reversi")
PY
then
  fail 'home page content check failed'
fi

setting=$(python3 -I -c 'import json; print(json.dumps({"mMode":1,"mPlayer":1}))')
status=$(curl -sS -o "$tmp/setting" -w '%{http_code}' -c "$tmp/cookies" --data-urlencode func=setSetting --data-urlencode "para=$setting" "$url/FrontController") || fail 'setting request failed'
[[ $status == 200 ]] || fail "setting returned HTTP $status"
if ! python3 -I - "$tmp/setting" <<'PY'
import json
import sys

if json.load(open(sys.argv[1], encoding="utf-8")).get("auth") != "[SUCCESS]":
    raise SystemExit("setting response was not successful")
PY
then
  fail 'setting response check failed'
fi

status=$(curl -sS -o "$tmp/play" -w '%{http_code}' -b "$tmp/cookies" -c "$tmp/cookies" --data-urlencode func=reversiPlay --data-urlencode y=2 --data-urlencode x=4 "$url/FrontController") || fail 'move request failed'
[[ $status == 200 ]] || fail "move returned HTTP $status"
if ! python3 -I - "$tmp/play" <<'PY'
import json
import sys

response = json.load(open(sys.argv[1], encoding="utf-8"))
if response.get("auth") != "[SUCCESS]":
    raise SystemExit("move response was not successful")
draws = [item for item in response.get("callbacks", {}).get("funcs", []) if item.get("func") == "DrawSingle"]
positions = {(item.get("param1"), item.get("param2"), item.get("param3")) for item in draws}
for position in (("2", "4", "1"), ("3", "4", "1")):
    if position not in positions:
        raise SystemExit(f"missing black DrawSingle at {position[:2]}")
PY
then
  fail 'move response check failed'
fi

status=$(curl -sS -o "$tmp/secure-setting" -D "$tmp/secure-headers" -w '%{http_code}' -H 'X-Forwarded-Proto: https' --data-urlencode func=setSetting --data-urlencode "para=$setting" "$url/FrontController") || fail 'secure setting request failed'
[[ $status == 200 ]] || fail "secure setting returned HTTP $status"
if ! python3 -I - "$tmp/secure-headers" <<'PY'
from pathlib import Path
import sys

lines = [line.strip().lower() for line in Path(sys.argv[1]).read_text(errors="replace").splitlines()]
for name in (".aspnetcore.session", "reversi-game"):
    if not any(line.startswith("set-cookie:") and line.split(":", 1)[1].strip().startswith(name + "=") and any(attribute.strip() == "secure" for attribute in line.split(";")) for line in lines):
        raise SystemExit(f"{name} Set-Cookie is missing secure")
if "x-content-type-options: nosniff" not in lines:
    raise SystemExit("X-Content-Type-Options: nosniff is missing")
if "referrer-policy: same-origin" not in lines:
    raise SystemExit("Referrer-Policy: same-origin is missing")
PY
then
  fail 'secure response header check failed'
fi
# サーバーが停止の合図 (SIGTERM) を受け取れないと、待ち時間の後に強制終了され、終了コードが 137 になる
docker stop -t 10 "$container" >/dev/null || fail 'docker stop failed'
code=$(docker inspect -f '{{.State.ExitCode}}' "$container") || fail 'could not determine exit code'
[[ $code == 0 ]] || fail "server did not stop cleanly: exit code $code"
echo 'smoke-image: ok'
