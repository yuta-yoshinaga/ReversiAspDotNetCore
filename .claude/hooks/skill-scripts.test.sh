#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd); TMP=$(mktemp -d); trap 'rm -rf "$TMP"' EXIT
# Mutation classifications, duplicate literals, and byte-for-byte restore.
f="$TMP/m.cs"; printf '\357\273\277old\r\n' >"$f"; orig=$(od -An -tx1 "$f")
run(){ local name=$1 want=$2; shift 2; local rc=0; "$@" >"$TMP/out" 2>&1 || rc=$?; [[ $rc == "$want" ]] || { echo "FAIL $name ($rc != $want)"; cat "$TMP/out"; exit 1; }; echo "ok $name"; }
run 'mutation proven' 0 bash "$ROOT/.claude/skills/mutation-proof/scripts/mutate.sh" "$f" old new -- bash -c 'grep -q new "$1" && exit 1 || exit 0' _ "$f"
[[ $(od -An -tx1 "$f") == "$orig" ]] || { echo 'FAIL mutation restore bytes'; exit 1; }
run 'mutation not proven' 1 bash "$ROOT/.claude/skills/mutation-proof/scripts/mutate.sh" "$f" old new -- true
run 'broken baseline' 1 bash "$ROOT/.claude/skills/mutation-proof/scripts/mutate.sh" "$f" old new -- false
printf 'old old\n' >"$f"; run 'duplicate zero matches' 3 bash "$ROOT/.claude/skills/mutation-proof/scripts/mutate.sh" "$f" nope new -- true
run 'duplicate two matches' 3 bash "$ROOT/.claude/skills/mutation-proof/scripts/mutate.sh" "$f" old new -- true
# The merge gate uses only the four configured required jobs.
mkdir -p "$TMP/bin"; cat >"$TMP/bin/gh" <<'GH'
#!/usr/bin/env bash
case "$*" in
  *headRefOid*) echo "${HEAD:-abc}" ;;
  *checks*) default='[{"bucket":"pass","name":"Hook Tests"},{"bucket":"pass","name":"Backend Lint"},{"bucket":"pass","name":"Backend Tests"},{"bucket":"pass","name":"Docker Image"}]'; printf '%s\n' "${CHECKS:-$default}" ;;
  *comments*) echo 0 ;;
  *reviews*) echo 0 ;;
  *api*) echo '' ;;
esac
GH
chmod +x "$TMP/bin/gh"; export PATH="$TMP/bin:$PATH" GATE_RETRY_WAIT=0
run 'merge gate all pass' 0 bash "$ROOT/.claude/skills/land-pr/scripts/merge-gate.sh" 1 abc
run 'merge gate wrong head' 1 env HEAD=wrong bash "$ROOT/.claude/skills/land-pr/scripts/merge-gate.sh" 1 abc
run 'merge gate missing required job' 1 env CHECKS='[{"bucket":"pass","name":"Hook Tests"}]' bash "$ROOT/.claude/skills/land-pr/scripts/merge-gate.sh" 1 abc
run 'merge gate pending' 1 env CHECKS='[{"bucket":"pending","name":"Hook Tests"}]' bash "$ROOT/.claude/skills/land-pr/scripts/merge-gate.sh" 1 abc
run 'merge gate fail' 1 env CHECKS='[{"bucket":"fail","name":"Hook Tests"}]' bash "$ROOT/.claude/skills/land-pr/scripts/merge-gate.sh" 1 abc
echo 'skill scripts: ok'
