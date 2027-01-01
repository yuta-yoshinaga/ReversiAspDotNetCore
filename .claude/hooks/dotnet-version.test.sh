#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT

check_versions() {
  python3 -I - "$1" <<'PY'
import pathlib
import re
import sys

root = pathlib.Path(sys.argv[1])
app = (root / "ReversiAspDotNetCore/ReversiAspDotNetCore.csproj").read_text()
tests = (root / "ReversiAspDotNetCore.Tests/ReversiAspDotNetCore.Tests.csproj").read_text()
dockerfile = (root / "Dockerfile").read_text()
wrapper = (root / "scripts/dotnet.sh").read_text()

def require(pattern, source, label):
    match = re.search(pattern, source, re.MULTILINE)
    if not match:
        raise SystemExit(f"FAIL: cannot read {label}")
    return match.group(1)

sdk_version = require(r"^sdk_version=([0-9]+\.[0-9]+)$", wrapper, "SDK version")
if "image=${REVERSI_DOTNET_IMAGE:-mcr.microsoft.com/dotnet/sdk:$sdk_version}" not in wrapper:
    raise SystemExit("FAIL: default SDK image does not use sdk_version")
if 'grep -Eq "^${sdk_version//./\\\\.}\\\\."' not in wrapper:
    raise SystemExit("FAIL: host SDK check does not use sdk_version")

versions = [
    require(r"<TargetFramework>net([0-9]+\.[0-9]+)</TargetFramework>", app, "application TargetFramework"),
    require(r"<TargetFramework>net([0-9]+\.[0-9]+)</TargetFramework>", tests, "test TargetFramework"),
]
images = re.findall(r"^FROM mcr\.microsoft\.com/dotnet/(?:aspnet|sdk):([0-9]+\.[0-9]+)(?:@sha256:[0-9a-f]{64})?(?:\s|$)", dockerfile, re.MULTILINE)
if len(images) != 2:
    raise SystemExit("FAIL: expected both Docker .NET images")
versions.extend(images)
versions.append(sdk_version)
if len(set(versions)) != 1:
    raise SystemExit("FAIL: .NET major.minor versions disagree: " + ", ".join(versions))
PY
}

check_versions "$ROOT"
mkdir -p "$TMP/ReversiAspDotNetCore" "$TMP/ReversiAspDotNetCore.Tests" "$TMP/scripts"
cp "$ROOT/ReversiAspDotNetCore/ReversiAspDotNetCore.csproj" "$TMP/ReversiAspDotNetCore/"
cp "$ROOT/ReversiAspDotNetCore.Tests/ReversiAspDotNetCore.Tests.csproj" "$TMP/ReversiAspDotNetCore.Tests/"
cp "$ROOT/Dockerfile" "$TMP/"
cp "$ROOT/scripts/dotnet.sh" "$TMP/scripts/"
sed -i 's/net10\.0/net9.0/' "$TMP/ReversiAspDotNetCore.Tests/ReversiAspDotNetCore.Tests.csproj"
if check_versions "$TMP" >/dev/null 2>&1; then
  echo 'FAIL: inconsistent copied project version was accepted'
  exit 1
fi
cp "$ROOT/ReversiAspDotNetCore.Tests/ReversiAspDotNetCore.Tests.csproj" "$TMP/ReversiAspDotNetCore.Tests/"
digest='0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef'
sed -i -E "s#^(FROM mcr\\.microsoft\\.com/dotnet/(sdk|aspnet):[0-9]+\\.[0-9]+)(@sha256:[0-9a-f]{64})?#\\1@sha256:$digest#" "$TMP/Dockerfile"
check_versions "$TMP"
sed -i -E "s#^(FROM mcr\\.microsoft\\.com/dotnet/(sdk|aspnet):[0-9]+\\.[0-9]+)(@sha256:[0-9a-f]{64})?#\\1@sha256:$digest#" "$TMP/Dockerfile"
check_versions "$TMP"
echo 'dotnet versions: ok'
