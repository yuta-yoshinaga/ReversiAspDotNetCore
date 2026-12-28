#!/usr/bin/env bash
set -euo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/bin"
cat > "$tmp/bin/git" <<'SH'
#!/usr/bin/env bash
if [[ $1 == rev-parse ]]; then exit 0; fi
if [[ $1 == diff && $2 == --name-only ]]; then [[ -z ${FAKE_CHANGED:-} ]] || printf '%s\0' "$FAKE_CHANGED"; exit 0; fi
if [[ $1 == diff && $2 == --no-ext-diff ]]; then
  printf '%s\n' '@@ -0,0 +1,5 @@' '+one' '+two' '+three' '+four' '+five'
  exit 0
fi
if [[ $1 == ls-files && $2 == --others ]]; then exit 0; fi
if [[ $1 == ls-files && $2 == --error-unmatch ]]; then exit 0; fi
exec /usr/bin/git "$@"
SH
cat > "$tmp/bin/dotnet" <<'SH'
#!/usr/bin/env bash
while (($#)); do if [[ $1 == --results-directory ]]; then results=$2; shift 2; else shift; fi; done
mkdir -p "$results"
cat > "$results/run.trx" <<'XML'
<TestRun><ResultSummary><Counters total="1" executed="1" passed="1" failed="0" /></ResultSummary></TestRun>
XML
if [[ ${NO_COVERAGE:-0} == 1 ]]; then exit 0; fi
cat > "$results/coverage.cobertura.xml" <<XML
<coverage><sources><source>$TEST_REPO</source></sources><packages><package><classes><class filename="ReversiAspDotNetCore/Model/MyReversi.cs"><lines><line number="1" hits="1"/><line number="2" hits="1"/><line number="3" hits="1"/><line number="4" hits="${HIT_FOUR:-1}"/><line number="5" hits="${HIT_FIVE:-0}"/></lines></class></classes></package></packages></coverage>
XML
SH
chmod +x "$tmp/bin/"*
export PATH="$tmp/bin:$PATH" TEST_REPO="$root" FAKE_CHANGED='ReversiAspDotNetCore/Model/MyReversi.cs'
# No in-scope changes returns without starting tests.
FAKE_CHANGED='' bash "$root/.claude/skills/coverage-gate/scripts/coverage-gate.sh" develop >"$tmp/out"
grep -q 'skipping tests' "$tmp/out"
# Exactly 80 percent is accepted, while 60 percent fails.
bash "$root/.claude/skills/coverage-gate/scripts/coverage-gate.sh" develop >"$tmp/out"
grep -q '4/5 changed executable lines (80.0%)' "$tmp/out"
if HIT_FOUR=0 bash "$root/.claude/skills/coverage-gate/scripts/coverage-gate.sh" develop >"$tmp/out" 2>&1; then
  echo 'coverage-gate accepted coverage below 80 percent' >&2
  exit 1
fi
if NO_COVERAGE=1 bash "$root/.claude/skills/coverage-gate/scripts/coverage-gate.sh" develop >"$tmp/out" 2>&1; then
  echo 'coverage-gate accepted missing coverage report' >&2
  exit 1
fi
# Base validation is an exit-2 failure when the ref is missing.
cat > "$tmp/bin/git" <<'SH'
#!/usr/bin/env bash
if [[ $1 == rev-parse ]]; then exit 1; fi
exec /usr/bin/git "$@"
SH
chmod +x "$tmp/bin/git"
set +e
bash "$root/.claude/skills/coverage-gate/scripts/coverage-gate.sh" nonexistent >"$tmp/out" 2>&1
status=$?
set -e
[[ $status == 2 ]]
