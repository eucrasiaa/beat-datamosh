#!/bin/bash
# Runs the finished Mac app on a real Mac: signature, first-run download, a real mosh, then the window.
set -x
Z="$1"; W=$(mktemp -d); ditto -xk "$Z" "$W"; A="$W/Datamosh.app"; sw_vers; uname -m
codesign --verify --deep --strict --verbose=2 "$A" || exit 1
spctl -a -vv "$A"
H="$HOME/Library/Application Support/beat-datamosh"; mkdir -p "$H/jobs"
printf 'do=listen\ninput=/nope.mp4\n' > "$H/jobs/1.job"; "$A/Contents/MacOS/Datamosh"; cat "$H/jobs/1.status"; ls -la "$H"
printf 'do=listen\ninput=%s\n' "$PWD/example.jpg" > "$H/jobs/2.job"; "$A/Contents/MacOS/Datamosh"; cat "$H/jobs/2.status"
F="$H/ffmpeg"; [ -x "$F" ] || F=$(command -v ffmpeg); "$F" -v error -y -f lavfi -i "testsrc2=s=1280x720:r=30:d=6" -f lavfi -i "aevalsrc='sin(2*PI*55*t)*exp(-12*mod(t,0.405405))':d=6" -c:v libx264 -pix_fmt yuv420p -c:a aac "$W/it's \"a\" test.mp4" || exit 1
printf 'do=mosh\ninput=%s\noutput=%s\nbpm=148\nevery=2\nmelt=1\n' "$W/it's \"a\" test.mp4" "$W/out.mp4" > "$H/jobs/3.job"; open -W -n "$A"; cat "$H/jobs/3.status"; ls -la "$W"; [ -s "$W/out.mp4" ] || exit 1
open -n "$A"; sleep 25; screencapture -x popup.png; pgrep -l afplay; ls -la "$H"; [ -s "$H/song.m4a" ] || exit 1; pkill -x Datamosh; pkill afplay; sleep 2
open -n "$A" --args "$W/it's \"a\" test.mp4"; sleep 40; screencapture -x screen.png; pgrep -l Datamosh afplay; pgrep -q Datamosh || exit 1
mkdir -p "$HOME/Library/Preferences/Adobe/After Effects/25.0"; sudo mkdir -p "/Applications/Adobe Premiere Pro 2025" "/Applications/DaVinci Resolve"
"./INSTALL ADD-ONS ON MAC.command" || exit 1
codesign --verify --deep --strict /Applications/Datamosh.app || exit 1
[ -f "$HOME/Library/Preferences/Adobe/After Effects/25.0/Scripts/ScriptUI Panels/Datamosh to BPM.jsx" ] && [ -f "$HOME/Library/Application Support/Adobe/CEP/extensions/com.middeko.beatdatamosh/META-INF/signatures.xml" ] && [ -f "$HOME/Library/Application Support/Blackmagic Design/DaVinci Resolve/Fusion/Scripts/Utility/Datamosh to BPM.lua" ] || exit 1
