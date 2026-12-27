$ErrorActionPreference = 'Stop'
try {
    $repo = Split-Path -Parent $PSScriptRoot
    $dir = Join-Path $env:LOCALAPPDATA 'beat-datamosh'
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $exe = Join-Path $dir 'Datamosh.exe'
    Copy-Item -LiteralPath (Join-Path $repo 'Datamosh.exe') -Destination $exe -Force
    $panel = Join-Path $env:APPDATA 'Adobe\CEP\extensions\com.middeko.beatdatamosh'
    if (Test-Path -LiteralPath $panel) { Remove-Item -LiteralPath $panel -Recurse -Force }
    New-Item -ItemType Directory -Path $panel -Force | Out-Null
    # The .zxp is a zip with a signature inside, so Premiere accepts it without developer mode.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $PSScriptRoot 'Datamosh to BPM.zxp'), $panel)
    Write-Host 'Opening the app once so it can get what it needs. You can close it when it says to drop a video in.'
    Start-Process -FilePath $exe
    Write-Host 'DONE. Restart Premiere, then open Window > Extensions > Datamosh to BPM' -ForegroundColor Green
} catch {
    Write-Host "STOPPED: $($_.Exception.Message)" -ForegroundColor Red
}
