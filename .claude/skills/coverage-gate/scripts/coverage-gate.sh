#!/usr/bin/env bash
set -uo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../../../.." && pwd)
cd "$root"
base=${1:-develop}
if ! git rev-parse --verify --quiet "${base}^{commit}" >/dev/null; then
  echo "coverage-gate: base ref does not exist: $base" >&2
  exit 2
fi
python3 -I - "$base" <<'PY'
import pathlib, subprocess, sys
base = sys.argv[1]
root = pathlib.Path.cwd()
def git(*args):
    return subprocess.run(['git', *args], cwd=root, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
changed = set()
result = git('diff', '--name-only', '-z', f'{base}', '--', 'ReversiAspDotNetCore')
if result.returncode:
    print(result.stderr, file=sys.stderr); raise SystemExit(2)
changed.update(x for x in result.stdout.split('\0') if x)
result = git('diff', '--cached', '--name-only', '-z', '--', 'ReversiAspDotNetCore')
changed.update(x for x in result.stdout.split('\0') if x)
result = git('ls-files', '--others', '--exclude-standard', '-z', '--', 'ReversiAspDotNetCore')
changed.update(x for x in result.stdout.split('\0') if x)
targets = sorted(p for p in changed if p.endswith('.cs') and p.startswith('ReversiAspDotNetCore/') and pathlib.PurePosixPath(p).name not in {'Program.cs', 'Startup.cs'})
if not targets:
    print('coverage-gate: no changed in-scope C# files; skipping tests')
    raise SystemExit(0)
print('\n'.join(targets))
PY
status=$?
if (( status != 0 )); then exit "$status"; fi
mapfile -t files < <(python3 -I - "$base" <<'PY'
import pathlib, subprocess, sys
base=sys.argv[1]
changed=set()
for args in (['diff','--name-only','-z',base,'--','ReversiAspDotNetCore'], ['diff','--cached','--name-only','-z','--','ReversiAspDotNetCore'], ['ls-files','--others','--exclude-standard','-z','--','ReversiAspDotNetCore']):
    changed.update(x for x in subprocess.check_output(['git',*args]).decode().split('\0') if x)
for p in sorted(changed):
    if p.endswith('.cs') and p.startswith('ReversiAspDotNetCore/') and pathlib.PurePosixPath(p).name not in {'Program.cs','Startup.cs'}: print(p)
PY
)
if ((${#files[@]} == 0)); then exit 0; fi
results=$(mktemp -d "$root/TestResults/coverage-gate.XXXXXXXX") || exit 1
trap 'rm -rf -- "$results"' EXIT
TEST_RESULTS_DIR="$results" "$root/scripts/test.sh"
status=$?
if (( status != 0 )); then echo 'coverage-gate: tests failed' >&2; exit 1; fi
python3 -I - "$base" "$results" "${files[@]}" <<'PY'
import pathlib, re, subprocess, sys, xml.etree.ElementTree as ET
base, results = sys.argv[1:3]
files = sys.argv[3:]
root = pathlib.Path.cwd()
coverage = list(pathlib.Path(results).rglob('coverage.cobertura.xml'))
if not coverage:
    print('coverage-gate: coverage.cobertura.xml was not produced', file=sys.stderr); raise SystemExit(1)
covered = {}
for report in coverage:
    try: doc = ET.parse(report).getroot()
    except (OSError, ET.ParseError) as exc:
        print(f'coverage-gate: invalid coverage report: {exc}', file=sys.stderr); raise SystemExit(1)
    sources=[pathlib.Path(s.text or '') for s in doc.findall('./sources/source')]
    for cls in doc.findall('.//class'):
        name=cls.attrib.get('filename','')
        candidates=[pathlib.Path(name)]
        for source in sources: candidates.extend((source/pathlib.Path(name), root/source/pathlib.Path(name)))
        resolved=next((p.resolve() for p in candidates if p.is_file()),None)
        if resolved is None: continue
        key=resolved.relative_to(root).as_posix() if resolved.is_relative_to(root) else str(resolved)
        for line in cls.findall('./lines/line'):
            n=int(line.attrib['number']); hits=int(line.attrib.get('hits','0'))
            covered.setdefault(key,{})[n]=max(hits,covered.setdefault(key,{}).get(n,0))

def changed_lines(path):
    p=subprocess.run(['git','diff','--no-ext-diff','--unified=0',base,'--',path],stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
    if p.returncode: raise RuntimeError(p.stderr)
    out=set(); current=0
    for line in p.stdout.splitlines():
        m=re.match(r'@@ -\d+(?:,\d+)? \+(\d+)(?:,(\d+))? @@',line)
        if m:
            current=int(m.group(1)); count=int(m.group(2) or '1')
            if count==0: current-=1
            continue
        if line.startswith('+') and not line.startswith('+++'): out.add(current); current+=1
        elif line.startswith(' ') or line.startswith('\\'): current+=1
    untracked=subprocess.run(['git','ls-files','--error-unmatch',path],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL).returncode != 0
    if untracked:
        out=set(range(1,len((root/path).read_text(encoding='utf-8-sig').splitlines())+1))
    return out
failed=False
for path in files:
    if not (root/path).is_file():
        print(f'{path}: deleted file; no changed executable lines')
        continue
    lines=changed_lines(path)
    report=covered.get(path)
    if report is None:
        source=(root/path).read_text(encoding='utf-8-sig')
        has_body=bool(re.search(r'\b(?:if|for|foreach|while|switch|try|catch|return|throw|await)\b|=>|\{[^}]*\S',source))
        if has_body:
            print(f'{path}: no coverage entries for file with a method body'); failed=True
        else: print(f'{path}: no executable changed lines')
        continue
    executable={n for n in lines if n in report}
    if not executable:
        print(f'{path}: no changed executable lines'); continue
    hit=sum(report[n]>0 for n in executable); total=len(executable)
    percent=hit*100/total
    print(f'{path}: {hit}/{total} changed executable lines ({percent:.1f}%)')
    if hit*5 < total*4: failed=True
if failed:
    print('coverage-gate: FAIL (80% required per changed file)',file=sys.stderr); raise SystemExit(1)
print('coverage-gate: PASS')
PY
