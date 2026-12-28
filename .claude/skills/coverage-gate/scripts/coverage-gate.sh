#!/usr/bin/env bash
set -uo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../../../.." && pwd)
cd "$root" || exit 2
base=${1:-develop}
if ! git rev-parse --verify --quiet "${base}^{commit}" >/dev/null; then echo "coverage-gate: base ref does not exist: $base" >&2; exit 2; fi
merge=$(git merge-base "$base" HEAD 2>/dev/null) || { echo "coverage-gate: no merge-base for $base and HEAD" >&2; exit 2; }
mkdir -p "$root/TestResults" || exit 1
file_list=$(python3 -I - "$merge" <<'PY'
import pathlib,subprocess,sys
base=sys.argv[1]; root=pathlib.Path.cwd()
def run(*a): return subprocess.run(['git',*a],stdout=subprocess.PIPE,stderr=subprocess.PIPE)
tracked=run('ls-files','-z','--','ReversiAspDotNetCore')
if tracked.returncode: print(tracked.stderr.decode(),file=sys.stderr); raise SystemExit(2)
targets=[x.decode() for x in tracked.stdout.split(b'\0') if x.endswith(b'.cs') and pathlib.PurePosixPath(x.decode()).name not in {'Program.cs','Startup.cs'}]
if not targets:
 print('coverage-gate: no tracked C# target files',file=sys.stderr); raise SystemExit(2)
changed=set()
for args in (('diff','--name-only','-z',base,'--','ReversiAspDotNetCore'),('diff','--cached','--name-only','-z','--','ReversiAspDotNetCore'),('ls-files','--others','--exclude-standard','-z','--','ReversiAspDotNetCore')):
 r=run(*args)
 if r.returncode: print(r.stderr.decode(),file=sys.stderr); raise SystemExit(2)
 changed.update(x.decode() for x in r.stdout.split(b'\0') if x)
for p in sorted(changed):
 if p.startswith('ReversiAspDotNetCore/') and p.endswith('.cs') and pathlib.PurePosixPath(p).name not in {'Program.cs','Startup.cs'}: print(p)
PY
)
status=$?; (( status == 0 )) || exit "$status"
mapfile -t files <<< "$file_list"
if [[ -z $file_list ]]; then files=(); fi
if ((${#files[@]}==0)); then echo 'coverage-gate: no changed in-scope C# files; skipping tests'; exit 0; fi
results=$(mktemp -d "$root/TestResults/coverage-gate.XXXXXXXX") || exit 1
trap 'rm -rf -- "$results"' EXIT
TEST_RESULTS_DIR="$results" "$root/scripts/test.sh"
status=$?; if ((status)); then echo 'coverage-gate: tests failed' >&2; exit 1; fi
python3 -I - "$merge" "$results" "${files[@]}" <<'PY'
import pathlib,re,subprocess,sys,xml.etree.ElementTree as ET
base,results=sys.argv[1:3]; files=sys.argv[3:]; root=pathlib.Path.cwd()
reports=list(pathlib.Path(results).rglob('coverage.cobertura.xml'))
if not reports: print('coverage-gate: coverage.cobertura.xml was not produced',file=sys.stderr); raise SystemExit(1)
covered={}
for report in reports:
 doc=ET.parse(report).getroot(); sources=[pathlib.Path(x.text or '') for x in doc.findall('./sources/source')]
 for cls in doc.findall('.//class'):
  name=cls.attrib.get('filename',''); candidates=[pathlib.Path(name)]
  for src in sources: candidates.extend((src/pathlib.Path(name),root/src/pathlib.Path(name)))
  file=next((x.resolve() for x in candidates if x.is_file()),None)
  if file is None: continue
  key=file.relative_to(root).as_posix() if file.is_relative_to(root) else str(file)
  rows=covered.setdefault(key,{})
  for line in cls.findall('./lines/line'):
   n=int(line.attrib['number']); rows[n]=max(rows.get(n,0),int(line.attrib.get('hits',0)))
def diff_lines(path):
 r=subprocess.run(['git','diff','--no-ext-diff','--unified=0',base,'--',path],stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
 if r.returncode: raise RuntimeError(r.stderr)
 out=set(); n=0
 for line in r.stdout.splitlines():
  m=re.match(r'@@ -\d+(?:,\d+)? \+(\d+)(?:,(\d+))? @@',line)
  if m: n=int(m.group(1)); count=int(m.group(2) or 1); n-=1 if count==0 else 0; continue
  if line.startswith('+') and not line.startswith('+++'): out.add(n); n+=1
  elif line.startswith(' ') or line.startswith('\\'): n+=1
 if subprocess.run(['git','ls-files','--error-unmatch',path],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL).returncode:
  out=set(range(1,len((root/path).read_text(encoding='utf-8-sig').splitlines())+1))
 return out
failed=False
for path in files:
 if not (root/path).is_file(): continue
 changed=diff_lines(path); report=covered.get(path)
 if report is None:
  src=(root/path).read_text(encoding='utf-8-sig')
  # A method body requires a declaration followed by a brace; enum/interface braces do not qualify.
  body=bool(re.search(r'\b(?!if\b|for\b|foreach\b|while\b|switch\b|catch\b|using\b|lock\b)[A-Za-z_]\w*(?:<[^>]+>)?\s*\([^;{}]*\)\s*(?:where[^{}]+)?(?:\{|=>)',src))
  if body: print(f'{path}: no coverage entries for file with a method body'); failed=True
  else: print(f'{path}: no executable changed lines')
  continue
 executable={n for n in changed if n in report}
 if not executable: print(f'{path}: no changed executable lines'); continue
 hits=sum(report[n]>0 for n in executable); total=len(executable); print(f'{path}: {hits}/{total} changed executable lines ({hits*100/total:.1f}%)')
 if hits*5<total*4: failed=True
if failed: print('coverage-gate: FAIL (80% required per changed file)',file=sys.stderr); raise SystemExit(1)
print('coverage-gate: PASS')
PY
