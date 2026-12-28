#!/usr/bin/env bash
set -euo pipefail

ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
R="$TMP/repo"
mkdir -p "$R/.claude/hooks/lib" "$R/scripts" "$R/sub dir" "$TMP/other"
cp "$ROOT/.claude/hooks/csharp-build-guard.sh" "$R/.claude/hooks/"
cp "$ROOT/.claude/hooks/lib/shell_segments.py" "$R/.claude/hooks/lib/"
git -C "$R" init -q
git -C "$R" config user.name Test
git -C "$R" config user.email test@example.invalid
git -C "$TMP/other" init -q
cat >"$R/scripts/lint.sh" <<'LINT'
#!/usr/bin/env bash
echo run >>"$LINT_LOG"
exit "${LINT_RC:-0}"
LINT
chmod +x "$R/scripts/lint.sh"
touch "$R/変更 file.cs"
export LINT_LOG="$TMP/lint.log"

invoke() {
  local command=$1
  printf '%s' "$(jq -cn --arg c "$command" '{tool_input:{command:$c}}')" |
    (cd "$R" && bash .claude/hooks/csharp-build-guard.sh)
}

[[ $(invoke 'echo git commit') == '{}' ]]
[[ ! -e "$LINT_LOG" ]]
[[ $(invoke 'cd "sub dir" && git commit -m x') == '{}' ]]
[[ $(wc -l <"$LINT_LOG") == 1 ]]
[[ $(invoke "git -C '$R' commit -m x") == '{}' ]]
[[ $(wc -l <"$LINT_LOG") == 2 ]]
[[ $(invoke "git -C '$TMP/other' commit -m x") == '{}' ]]
[[ $(wc -l <"$LINT_LOG") == 2 ]]

export LINT_RC=19
out=$(invoke 'env FOO=bar git commit -m x')
grep -q '"permissionDecision" *: *"deny"' <<<"$out"
grep -q 'exit 19' <<<"$out"
[[ $(wc -l <"$LINT_LOG") == 3 ]]
rm "$R/変更 file.cs"
: >"$LINT_LOG"
[[ $(invoke 'git commit -m x') == '{}' ]]
[[ ! -s "$LINT_LOG" ]]
echo 'csharp-build-guard: ok'
