$ErrorActionPreference = 'Stop'
try {
    $repo = Split-Path -Parent $PSScriptRoot
    $dir = Join-Path $env:LOCALAPPDATA 'beat-datamosh'
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $exe = Join-Path $dir 'Datamosh.exe'
    Copy-Item -LiteralPath (Join-Path $repo 'Datamosh.exe') -Destination $exe -Force
    $scripts = Join-Path $env:APPDATA 'Blackmagic Design\DaVinci Resolve\Support\Fusion\Scripts\Utility'
    New-Item -ItemType Directory -Path $scripts -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Datamosh to BPM.lua') -Destination $scripts -Force
    Write-Host 'Opening the app once so it can get what it needs. You can close it when it says to drop a video in.'
    Start-Process -FilePath $exe
    Write-Host 'DONE. In Resolve, open Workspace > Scripts > Datamosh to BPM' -ForegroundColor Green
} catch {
    Write-Host "STOPPED: $($_.Exception.Message)" -ForegroundColor Red
}
