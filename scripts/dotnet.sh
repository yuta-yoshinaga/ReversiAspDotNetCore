#!/usr/bin/env bash
set -uo pipefail
if command -v dotnet >/dev/null 2>&1; then
  exec dotnet "$@"
fi
if ! command -v docker >/dev/null 2>&1; then
  echo 'dotnet.sh: dotnet and docker are both unavailable' >&2
  exit 127
fi
repo=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)
current=$(pwd -P)
cache_root=${XDG_CACHE_HOME:-${HOME}/.cache}
cache="$cache_root/reversiaspdotnetcore-dotnet"
if ! mkdir -p "$cache"; then
  echo "dotnet.sh: cannot create NuGet cache: $cache" >&2
  exit 1
fi
image=${REVERSI_DOTNET_IMAGE:-mcr.microsoft.com/dotnet/sdk:3.1}
uid=$(id -u)
gid=$(id -g)
workdir=$repo
case "$current/" in
  "$repo/"*) workdir=$current ;;
esac
name="reversi-dotnet-$$-${RANDOM:-0}"
cleanup() {
  docker kill "$name" >/dev/null 2>&1 || true
}
interrupted=0
trap 'interrupted=130; cleanup' INT
trap 'interrupted=143; cleanup' TERM
args=(run --rm --init --name "$name" --user "$uid:$gid" -v "$repo:$repo:rw" -v "$cache:/home/dev:rw" -w "$workdir" -e HOME=/home/dev -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 "$image" dotnet)
docker "${args[@]}" "$@" <&0 &
docker_pid=$!
set +e
wait "$docker_pid"
status=$?
set -e
if (( interrupted )); then exit "$interrupted"; fi
exit "$status"
