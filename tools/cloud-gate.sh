#!/usr/bin/env bash
# The release gate in a Linux cloud container, so the PC never runs it (it has hard-frozen under full gates).
#
#   tools/cloud-gate.sh                  # the full gate
#   tools/cloud-gate.sh -Preset quick    # any tools/test.ps1 arguments, passed as given
#   tools/cloud-gate.sh --setup          # install what the gate needs, run nothing
#
# Run it from the root of a checkout of the commit to test. It installs whatever tools/test.ps1 needs that the
# container lacks (the .NET 10 SDK from Ubuntu's apt, pwsh as a .NET tool, Dalamud's dev files as DALAMUD_HOME), then
# runs the gate on every CPU, which takes about 35 to 55 minutes on 4 CPUs. A green full run of a clean tree writes
# "green <commit> full" to TestResults/green-stamp.txt, as on the PC: copied into the PC checkout's TestResults
# folder, it is the gate publish.ps1 asks for. A cloud session reaps a background process when its turn ends, so start
# this in the background and wait for it in the same turn. Exits with test.ps1's code.
set -euo pipefail

PwshVersion=7.6.0 # PowerShell's 7.7 .NET tool package doesn't run
DalamudZip=https://goatcorp.github.io/dalamud-distrib/latest.zip
DalamudZipMirror=https://raw.githubusercontent.com/goatcorp/dalamud-distrib/main/latest.zip # same file

setup_only=0
args=()
for arg in "$@"; do
    if [ "$arg" = --setup ]; then setup_only=1; else args+=("$arg"); fi
done

root=$(git rev-parse --show-toplevel)
cd "$root"
if [ ! -f tools/test.ps1 ] || [ ! -f AnoMech.sln ]; then
    echo "cloud-gate: run it from a NoirMech source checkout ($root has no tools/test.ps1 and AnoMech.sln)." >&2
    exit 1
fi

as_root() { if [ "$(id -u)" -eq 0 ]; then "$@"; else sudo "$@"; fi; }

if ! command -v dotnet >/dev/null 2>&1 || ! dotnet --list-sdks 2>/dev/null | grep -q '^10\.'; then
    echo "cloud-gate: installing the .NET 10 SDK"
    as_root apt-get update -qq
    as_root env DEBIAN_FRONTEND=noninteractive apt-get install -y -qq dotnet-sdk-10.0 >/dev/null 2>&1
fi
# A DOTNET_ROOT left pointing elsewhere (an environment's /root/.dotnet) stops the pwsh tool from finding the runtime.
DOTNET_ROOT=$(dirname "$(readlink -f "$(command -v dotnet)")")
export DOTNET_ROOT DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export PATH="$PATH:$HOME/.dotnet/tools"

if ! command -v pwsh >/dev/null 2>&1; then
    echo "cloud-gate: installing pwsh $PwshVersion"
    dotnet tool install --global PowerShell --version "$PwshVersion" >/dev/null
fi

if [ -z "${DALAMUD_HOME:-}" ] || [ ! -f "$DALAMUD_HOME/Dalamud.dll" ]; then
    export DALAMUD_HOME="$HOME/.dalamud/dev"
    if [ ! -f "$DALAMUD_HOME/Dalamud.dll" ]; then
        echo "cloud-gate: fetching Dalamud's dev files into $DALAMUD_HOME"
        mkdir -p "$DALAMUD_HOME"
        zip=$(mktemp --suffix=.zip)
        curl -fsSL -o "$zip" "$DalamudZip" || curl -fsSL -o "$zip" "$DalamudZipMirror"
        unzip -q -o "$zip" -d "$DALAMUD_HOME"
        rm -f "$zip"
    fi
fi
pwsh_version=$(pwsh -NoProfile -Command '$PSVersionTable.PSVersion.ToString()')
echo "cloud-gate: .NET $(dotnet --version), pwsh $pwsh_version, DALAMUD_HOME=$DALAMUD_HOME"
if [ "$setup_only" -eq 1 ]; then exit 0; fi

exec pwsh -NoProfile -File tools/test.ps1 "${args[@]}"
