#!/usr/bin/env bash
set -uo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
mode=${1:-full}; [[ $mode == quick || $mode == full ]] || { echo 'usage: receipt-check.sh [full|quick]' >&2; exit 2; }
tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
run(){ local name=$1; shift; (cd "$root" && "$@") >"$tmp/$name.out" 2>&1; local rc=$?; if ((rc)); then printf '%s\n' "$rc" >"$tmp/$name.rc"; fi; }
run hooks bash scripts/hooks-test.sh & hooks_pid=$!
run lint bash scripts/lint.sh
if [[ $mode == full ]]; then run test bash scripts/test.sh; run coverage bash .claude/skills/coverage-gate/scripts/coverage-gate.sh; fi
wait "$hooks_pid"
failed=0
for name in lint test coverage hooks; do [[ -f $tmp/$name.rc ]] || continue; failed=1; printf 'FAILED %s (exit %s)\n' "$name" "$(cat "$tmp/$name.rc")"; sed -n '1p' "$tmp/$name.out"; done
exit "$failed"
