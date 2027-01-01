#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
PASS=0; FAIL=0
check() {
  local label=$1 expected=$2; shift 2
  local rc=0
  "$@" >"$TMP/out" 2>&1 || rc=$?
  if [[ $rc == "$expected" ]]; then echo "ok - $label"; PASS=$((PASS + 1)); else echo "FAIL - $label expected $expected got $rc"; cat "$TMP/out"; FAIL=$((FAIL + 1)); fi
}
site="$TMP/site"
git init -q "$site"
git -C "$site" config user.name test
git -C "$site" config user.email test@example.invalid
mkdir -p "$site/ReversiAspDotNetCore"
printf 'FROM base\n' > "$site/Dockerfile"
printf 'target\n' > "$site/.dockerignore"
printf 'app\n' > "$site/ReversiAspDotNetCore/App.cs"
git -C "$site" add .
old_tree=$(git -C "$site" write-tree)
old=$(printf 'initial\n' | git -C "$site" commit-tree "$old_tree")
git -C "$site" update-ref refs/heads/main "$old"
printf 'docs\n' > "$site/notes.md"
git -C "$site" add notes.md
same_tree=$(git -C "$site" write-tree)
same=$(printf 'docs\n' | git -C "$site" commit-tree "$same_tree" -p "$old")
git -C "$site" update-ref refs/heads/main "$same"
printf 'FROM changed\n' > "$site/Dockerfile"
git -C "$site" add Dockerfile
changed_tree=$(git -C "$site" write-tree)
changed=$(printf 'site-change\n' | git -C "$site" commit-tree "$changed_tree" -p "$same")
git -C "$site" update-ref refs/heads/main "$changed"
mkdir "$TMP/bin"
printf '#!/usr/bin/env bash\nprintf "%%s\\n" "$RUNS"\n' > "$TMP/bin/curl"
chmod +x "$TMP/bin/curl"
run_verify() {
  env -C "$site" PATH="$TMP/bin:$PATH" RUNS="$1" bash "$ROOT/scripts/verify-deploy.sh" https://site.invalid "$2" 0
}
check 'accepts the exact deployed commit' 0 run_verify "$changed" "$changed"
check 'accepts older commit with the same site files' 0 run_verify "$old" "$same"
check 'rejects different deployed site files' 1 run_verify "$old" "$changed"
[[ $FAIL == 0 ]]
echo "$PASS passed, $FAIL failed"
