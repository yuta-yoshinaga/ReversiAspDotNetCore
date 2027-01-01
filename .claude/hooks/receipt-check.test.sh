#!/usr/bin/env bash
set -euo pipefail

ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
R="$TMP/repo"
mkdir -p "$R/.claude/skills/coverage-gate/scripts" "$R/.claude"
cp "$ROOT/.claude/receipt-check.sh" "$R/.claude/receipt-check.sh"

for script in hooks-test lint test coverage; do
  path="$R/scripts/$script.sh"
  [[ $script == coverage ]] && path="$R/.claude/skills/coverage-gate/scripts/coverage-gate.sh"
  mkdir -p "$(dirname "$path")"
  cat >"$path" <<'SCRIPT'
#!/usr/bin/env bash
printf '%s\n' "${OUTPUT:-ok}" >&2
echo "${0##*/}" >>"$RAN"
if [[ -n ${LOSE_RESULTS:-} && $0 == *lint.sh ]]; then rm -rf "${TMPDIR:?}"/*; fi
exit "${RC:-0}"
SCRIPT
  chmod +x "$path"
done

export RAN="$TMP/ran"
mode=full
run() {
  local want=$1
  shift
  local rc=0
  : >"$RAN"
  (cd "$R" && env "$@" bash .claude/receipt-check.sh "$mode") >"$TMP/out" 2>&1 || rc=$?
  [[ $rc == "$want" ]]
}

run 1 RC=9 OUTPUT=$'start\nTest.cs(10,35): error CS0122: root cause\nlast line' || { cat "$TMP/out"; exit 1; }
grep -Fxq 'Test.cs(10,35): error CS0122: root cause' "$TMP/out"
run 1 RC=8 OUTPUT=$'start\nlast diagnostic' || { cat "$TMP/out"; exit 1; }
grep -q '^last diagnostic$' "$TMP/out"
run 0 RC=0 OUTPUT=ok || { cat "$TMP/out"; exit 1; }
grep -q '^receipt check: ok$' "$TMP/out"
[[ $(sort "$RAN" | paste -sd' ') == 'coverage-gate.sh hooks-test.sh lint.sh test.sh' ]]

# Without a place for the results nothing is checked, so that must not count as a pass.
run 1 TMPDIR="$TMP/missing" || { echo 'FAIL: passed without a temporary directory'; cat "$TMP/out"; exit 1; }
if grep -q '^receipt check: ok$' "$TMP/out"; then echo 'FAIL: reported ok without a temporary directory'; exit 1; fi
[[ ! -s $RAN ]]
# A check whose result was lost did not pass either.
mkdir "$TMP/lost"
run 1 TMPDIR="$TMP/lost" LOSE_RESULTS=1 || { echo 'FAIL: passed without the results'; cat "$TMP/out"; exit 1; }
grep -q '^FAILED lint (exit unknown)$' "$TMP/out"

# The quick mode does not miss the checks that it leaves out.
mode=quick
run 0 RC=0 || { cat "$TMP/out"; exit 1; }
[[ $(sort "$RAN" | paste -sd' ') == 'hooks-test.sh lint.sh' ]]
run 1 RC=7 || { cat "$TMP/out"; exit 1; }
echo 'receipt-check: ok'
