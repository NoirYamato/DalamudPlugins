#!/bin/bash
# Draws the plugin's windows to PNGs in <folder>/out, headless on Linux: ./tools/ui-preview.sh [folder] [test name filter]
# NOIRMECH_UI_SCALE is Dalamud's global scale (2 for a picture someone will look at). Gathers once, into the folder:
# ImGui as Dalamud 15.0.4.3 builds it, its icon font, a stand-in backdrop and the duties' banners.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
folder=${1:-$root/tests/AnoMech.Tests/obj/ui-preview}
filter=${2:-}
mkdir -p "$folder"/{fonts,art,out}
folder=$(cd "$folder" && pwd)
export DALAMUD_HOME=${DALAMUD_HOME:-/root/.dalamud/dev}

if [ ! -f "$folder/cimgui.so" ]; then
  sources=$(mktemp -d)
  git init -q "$sources"
  git -C "$sources" fetch -q --depth 1 https://github.com/goatcorp/gc-cimgui ecd32e56fe2f1d9072e01a090bc447b4f932e5d4
  git -C "$sources" checkout -q FETCH_HEAD
  git -C "$sources" submodule update -q --init --depth 1
  (cd "$sources" && g++ -O2 -w -shared -fPIC -o "$folder/cimgui.so" -DCIMGUI_EXPORTS -D__cdecl= \
    -DIMGUI_DISABLE_OBSOLETE_FUNCTIONS=1 '-DIMGUI_USER_CONFIG="cimgui_user.h"' -I. -Iimgui \
    cimgui.cpp cimgui_impl.cpp imgui/imgui.cpp imgui/imgui_demo.cpp imgui/imgui_draw.cpp imgui/imgui_tables.cpp imgui/imgui_widgets.cpp)
  rm -rf "$sources"
fi
fetch() { [ -f "$2" ] || curl -sSfL -o "$2" "$1"; }
fetch https://raw.githubusercontent.com/goatcorp/DalamudAssets/master/UIRes/FontAwesome710FreeSolid.otf "$folder/fonts/FontAwesome.otf"
cp -n "$root/AnoMech/Look/Fonts/Inter-Regular.ttf" "$folder/fonts/default.ttf" || true
icon() { fetch "https://v2.xivapi.com/api/asset?path=$1&format=png" "$folder/art/$2.png"; }
icon ui/loadingimage/-nowloading_base10_hr1.tex backdrop
for id in 112261 112296 112374 112469 112495 112518 112535 112551 112587 112625 112647 112658; do
  icon "ui/icon/112000/${id}_hr1.tex" $id
done

NOIRMECH_UI_PREVIEW=$folder dotnet test "$root/tests/AnoMech.Tests" -c Release --filter "FullyQualifiedName~WindowPreviews${filter:+&Name~$filter}"
echo "Pictures: $folder/out"
