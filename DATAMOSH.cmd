@echo off
setlocal
title beat-datamosh
if not exist "%~dp0datamosh.mjs" (
  echo Unzip the whole folder first, then drag your video onto DATAMOSH again.
  pause
  exit /b 1
)
set "HOME_DIR=%LOCALAPPDATA%\beat-datamosh"
if exist "%HOME_DIR%\node.exe" if exist "%HOME_DIR%\ffmpeg.exe" goto ready
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\get-tools.ps1"
if errorlevel 1 (
  pause
  exit /b 1
)
:ready
if "%~1"=="" (
  echo Ready. Now drag a video file onto the DATAMOSH icon.
  pause
  exit /b 0
)
set "BPM="
set /p "BPM=BPM of the song: "
"%HOME_DIR%\node.exe" "%~dp0datamosh.mjs" "%~1" --bpm "%BPM%"
pause
