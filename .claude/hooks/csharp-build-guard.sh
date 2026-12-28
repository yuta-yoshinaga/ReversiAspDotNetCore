#!/usr/bin/env bash
set -uo pipefail

payload=$(cat)
command=$(printf '%s' "$payload" | jq -r '.tool_input.command // ""')
hook_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd -P)
python3 -I - "$command" "$(dirname "${BASH_SOURCE[0]}")/lib/shell_segments.py" "$hook_root" <<'PY'
import importlib.util
import json
import os
import subprocess
import sys

command, parser_path, hook_root = sys.argv[1:]
spec = importlib.util.spec_from_file_location("shell_segments", parser_path)
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)

try:
    segments = module.segments(command)
except Exception:
    print("{}")
    raise SystemExit

def emit(value="{}"):
    print(value)

def git_args(words):
    index = 0
    while index < len(words) and (
        words[index] in {"sudo", "env", "command", "exec", "time"}
        or ("=" in words[index] and not words[index].startswith("-"))
    ):
        index += 1
    if index >= len(words) or os.path.basename(words[index]) != "git":
        return None
    args = words[index + 1:]
    git_c = None
    while args and args[0].startswith("-"):
        option = args[0]
        if option == "-C" and len(args) > 1:
            git_c = os.path.join(git_c or "", args[1])
        if option in {"-C", "-c", "--git-dir", "--work-tree"} and len(args) > 1:
            args = args[2:]
        else:
            args = args[1:]
    return args, git_c

commit_targets = []
cwd = os.getcwd()
for words in segments:
    if not words:
        continue
    if os.path.basename(words[0]) == "cd" and len(words) > 1:
        destination = os.path.abspath(os.path.join(cwd, os.path.expanduser(words[1])))
        if os.path.isdir(destination):
            cwd = destination
        continue
    parsed = git_args(words)
    if not parsed:
        continue
    args, git_c = parsed
    if args and args[0] == "commit" and not any(
        option in {"--help", "-h", "--dry-run"} for option in args[1:]
    ):
        target = os.path.abspath(os.path.join(cwd, git_c)) if git_c else cwd
        commit_targets.append(target)

if not commit_targets:
    emit()
    raise SystemExit

hook_repo = subprocess.run(
    ["git", "-C", hook_root, "rev-parse", "--show-toplevel"],
    stdout=subprocess.PIPE,
    stderr=subprocess.DEVNULL,
    check=False,
    text=True,
)
if hook_repo.returncode:
    emit()
    raise SystemExit
hook_repo_root = os.path.realpath(hook_repo.stdout.strip())

for target in commit_targets:
    repo = subprocess.run(
        ["git", "-C", target, "rev-parse", "--show-toplevel"],
        stdout=subprocess.PIPE,
        stderr=subprocess.DEVNULL,
        check=False,
        text=True,
    )
    if repo.returncode or os.path.realpath(repo.stdout.strip()) != hook_repo_root:
        continue

    status = subprocess.run(
        ["git", "-C", hook_repo_root, "status", "--porcelain", "-z", "--untracked-files=all"],
        stdout=subprocess.PIPE,
        stderr=subprocess.DEVNULL,
        check=False,
    )
    if status.returncode:
        continue

    paths = []
    records = status.stdout.split(b"\0")
    index = 0
    while index < len(records):
        record = records[index]
        index += 1
        if len(record) < 4:
            continue
        paths.append(record[3:])
        if record[:2] in {b"R ", b" R", b"C ", b" C", b"RC", b"CR"}:
            index += 1
    if not any(path.endswith((b".cs", b".csproj", b".sln", b".props", b".targets")) for path in paths):
        continue

    lint = subprocess.run(
        ["bash", os.path.join(hook_repo_root, "scripts", "lint.sh")],
        cwd=hook_repo_root,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        check=False,
        text=True,
    )
    if lint.returncode:
        reason = f"Blocked: C# build guard failed (exit {lint.returncode}).\n" + "\n".join(lint.stdout.splitlines()[-20:])
        print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "deny", "permissionDecisionReason": reason}}))
        raise SystemExit

emit()
PY
