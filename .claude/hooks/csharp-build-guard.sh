#!/usr/bin/env bash
set -uo pipefail
payload=$(cat); cmd=$(printf '%s' "$payload" | jq -r '.tool_input.command // ""')
python3 -I - "$cmd" "$(dirname "${BASH_SOURCE[0]}")/lib/shell_segments.py" <<'PY'
import importlib.util,os,subprocess,sys
command,path=sys.argv[1:]
spec=importlib.util.spec_from_file_location('shell_segments',path); mod=importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
def emit(x='{}'): print(x)
try: segments=mod.segments(command)
except Exception: emit(); raise SystemExit
commit=False
for words in segments:
 i=0
 while i<len(words) and (words[i] in {'sudo','env','command','exec','time'} or ('=' in words[i] and not words[i].startswith('-'))): i+=1
 if i<len(words) and os.path.basename(words[i])=='git':
  args=words[i+1:]
  while args and args[0].startswith('-'):
   if args[0] in {'-C','-c','--git-dir','--work-tree'} and len(args)>1: args=args[2:]
   else: args=args[1:]
  if args and args[0]=='commit' and not any(x in {'--help','-h','--dry-run'} for x in args[1:]): commit=True
if not commit: emit(); raise SystemExit
status=subprocess.run(['git','status','--porcelain'],stdout=subprocess.PIPE,text=True)
if status.returncode: emit(); raise SystemExit
if not any(line[3:].endswith(('.cs','.csproj','.sln','.props','.targets')) for line in status.stdout.splitlines()): emit(); raise SystemExit
p=subprocess.run(['bash','scripts/lint.sh'],stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True)
if p.returncode:
 reason=f'Blocked: C# build guard failed (exit {p.returncode}).\n'+ '\n'.join(p.stdout.splitlines()[-20:])
 import json
 print(json.dumps({'hookSpecificOutput':{'hookEventName':'PreToolUse','permissionDecision':'deny','permissionDecisionReason':reason}}))
else: emit()
PY
