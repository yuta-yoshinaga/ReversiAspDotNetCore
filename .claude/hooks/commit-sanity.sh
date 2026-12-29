#!/usr/bin/env bash
# PreToolUse(Bash): reject empty commits and staged conflict markers.
set -uo pipefail
payload=$(cat)
cmd=$(printf '%s' "$payload" | jq -r '.tool_input.command // ""')
python3 -I -B - "$cmd" "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/lib/shell_segments.py" <<'PY'
import importlib.util, json, os, re, subprocess, sys
source, parser_path = sys.argv[1:]
def emit(obj): print(json.dumps(obj))
def deny(reason): emit({'hookSpecificOutput':{'hookEventName':'PreToolUse','permissionDecision':'deny','permissionDecisionReason':reason}})
spec=importlib.util.spec_from_file_location('shell_segments',parser_path)
module=importlib.util.module_from_spec(spec)
try:
    spec.loader.exec_module(module); commands=module.commands(source, os.getcwd())
except Exception:
    print('{}'); sys.exit(0)
commits=[]; prior_mutator=False
mutators={'add','rm','mv','apply','cherry-pick','merge','rebase','reset','read-tree','checkout','restore'}
for name, words, directory in commands:
    if name != 'git': continue
    root, op, args = module.git_call(words, directory)
    if not op: continue
    if op in mutators: prior_mutator=True
    if op!='commit': continue
    commits.append((args,root,prior_mutator))
if not commits: print('{}'); sys.exit(0)
# Analyze each commit command; any deny blocks the tool call.
for a,root,mutated in commits:
    allow_empty=False; all_changes=False; pathspec=False; j=0; after=False
    while j<len(a):
        x=a[j]
        if x=='--': pathspec=bool(a[j+1:]); break
        if x in {'-a','--all','--amend','--allow-empty','--help','-h','--dry-run','--interactive','-p'}: allow_empty=True
        if x.startswith('-') and not x.startswith('--') and len(x)>1 and 'a' in x[1:]: allow_empty=True
        if x in {'-m','--message','-F','--file','--author','--date','--reuse-message','-C','--reedit-message','--fixup','--squash','--trailer','--cleanup','--strategy','-S','--gpg-sign'}:
            j+=2; continue
        if x.startswith('--message=') or x.startswith('--author=') or x.startswith('--date=') or x.startswith('--file='): j+=1; continue
        if not x.startswith('-'): pathspec=True
        j+=1
    if not allow_empty and not pathspec and not mutated:
        result=subprocess.run(['git','-C',root,'diff','--cached','--name-only'],stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,text=True)
        if result.returncode==0 and not result.stdout.strip():
            deny('Blocked: nothing is staged, so this commit would record zero changes. Check `git status` -- a `git add` that matched no paths is silent. Pass --allow-empty if an empty commit really is what you want.'); sys.exit(0)
    diff=['git','-C',root,'diff','--cached','--no-ext-diff','--src-prefix=a/','--dst-prefix=b/','-U0']
    if allow_empty and ('-a' in a or '--all' in a or any(c.startswith('-') and not c.startswith('--') and 'a' in c[1:] for c in a)) or pathspec:
        diff=['git','-C',root,'diff','HEAD','--no-ext-diff','--src-prefix=a/','--dst-prefix=b/','-U0']
    result=subprocess.run(diff,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,text=True)
    if result.returncode==0:
        file=''; found=[]
        for line in result.stdout.splitlines():
            if line.startswith('+++ b/'): file=line[6:]
            elif re.match(r'^\+(<<<<<<<|>>>>>>>)[ \t]',line) and file not in found: found.append(file)
        if found:
            deny('Blocked: staged content contains merge conflict markers. Build checks may catch these, but static files can reach users unnoticed. Resolve them in:\n'+'\n'.join(found)); sys.exit(0)
print('{}')
PY
