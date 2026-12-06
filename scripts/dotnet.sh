#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"
export PROGRAMFILES='C:\Program Files'
export PROGRAMDATA='C:\ProgramData'
export NUGET_PACKAGES="$ROOT\\.nuget\\packages"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER=1
export MSBUILDDISABLENODEREUSE=1
exec env 'PROGRAMFILES(X86)=C:\Program Files (x86)' "$ROOT\\.dotnet\\dotnet.exe" "$@"
