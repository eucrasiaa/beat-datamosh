@echo off
setlocal
if "%~1"=="" (
  echo Drag a video file onto this icon to datamosh it.
  pause
  exit /b 1
)
set "BPM="
set /p "BPM=BPM of the song: "
node.exe "%~dp0datamosh.mjs" "%~1" --bpm "%BPM%"
pause
