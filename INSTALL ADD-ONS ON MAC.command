#!/bin/bash
# Puts Datamosh in Applications and adds it to After Effects, Premiere Pro and DaVinci Resolve, if you have them.
cd "$(dirname "$0")" || exit 1
stop() { echo "STOPPED: $1"; exit 1; }
APPS="${DATAMOSH_APPS:-/Applications}"; [ -w "$APPS" ] || { APPS="$HOME/Applications"; mkdir -p "$APPS"; }
ZIP="Datamosh-Mac-Intel.zip"; [ "$(sysctl -n hw.optional.arm64 2>/dev/null)" = "1" ] && ZIP="Datamosh-Mac-Apple.zip"
rm -rf "$APPS/Datamosh.app"; ditto -xk "$ZIP" "$APPS" || stop "Couldn't put Datamosh in $APPS."
echo "Datamosh is in $APPS"
for V in "$HOME/Library/Preferences/Adobe/After Effects/"[0-9]*; do
  [ -d "$V" ] || continue
  mkdir -p "$V/Scripts/ScriptUI Panels" && cp "aftereffects/Datamosh to BPM.jsx" "$V/Scripts/ScriptUI Panels/" && echo "Added to After Effects $(basename "$V"). Restart it, then open Window > Datamosh to BPM.jsx"
done
if ls -d /Applications/Adobe\ Premiere* >/dev/null 2>&1; then
  P="$HOME/Library/Application Support/Adobe/CEP/extensions/com.middeko.beatdatamosh"
  rm -rf "$P"; mkdir -p "$P" && ditto -xk "premiere/Datamosh to BPM.zxp" "$P" && echo "Added to Premiere Pro. Restart it, then open Window > Extensions > Datamosh to BPM"
fi
if [ -d "/Applications/DaVinci Resolve" ]; then
  R="$HOME/Library/Application Support/Blackmagic Design/DaVinci Resolve/Fusion/Scripts/Utility"
  mkdir -p "$R" && cp "resolve/Datamosh to BPM.lua" "$R/" && echo "Added to DaVinci Resolve. Open Workspace > Scripts > Datamosh to BPM"
fi
echo "DONE. Open Datamosh once by hand before using the add-ons."
