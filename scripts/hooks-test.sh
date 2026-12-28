#!/usr/bin/env bash
set -uo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
shopt -s nullglob
tests=("$root"/.claude/hooks/*.test.sh)
if ((${#tests[@]} == 0)); then echo 'hooks-test: no hook tests found' >&2; exit 1; fi
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
pids=() names=()
for test_file in "${tests[@]}"; do
  name=${test_file#"$root"/}
  (bash "$test_file") >"$tmp/$(( ${#pids[@]} )).out" 2>&1 &
  pids+=("$!") names+=("$name")
done
failed=0
for i in "${!pids[@]}"; do
  if wait "${pids[$i]}"; then continue; fi
  failed=1
  printf '\nFAILED: %s\n' "${names[$i]}" >&2
  cat "$tmp/$i.out" >&2
done
exit "$failed"
