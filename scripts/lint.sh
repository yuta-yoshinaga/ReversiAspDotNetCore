#!/usr/bin/env bash
set -euo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
exec "$root/scripts/dotnet.sh" build "$root/ReversiAspDotNetCore.sln" --no-incremental -warnaserror
