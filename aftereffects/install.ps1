$ErrorActionPreference = 'Stop'
try {
    $repo = Split-Path -Parent $PSScriptRoot
    $dir = Join-Path $env:LOCALAPPDATA 'beat-datamosh'
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $exe = Join-Path $dir 'Datamosh.exe'
    Copy-Item -LiteralPath (Join-Path $repo 'Datamosh.exe') -Destination $exe -Force
    $root = Join-Path $env:APPDATA 'Adobe\After Effects'
    $versions = @()
    if (Test-Path -LiteralPath $root) { $versions = @(Get-ChildItem -LiteralPath $root -Directory | Where-Object { $_.Name -match '^\d+\.\d+' }) }
    if ($versions.Count -eq 0) { throw 'After Effects was not found. Open it once, close it, then run this again.' }
    foreach ($v in $versions) {
        $panels = Join-Path $v.FullName 'Scripts\ScriptUI Panels'
        New-Item -ItemType Directory -Path $panels -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Datamosh to BPM.jsx') -Destination $panels -Force
        Write-Host "Installed for After Effects $($v.Name)"
    }
    Write-Host 'Opening the app once so it can get what it needs. You can close it when it says to drop a video in.'
    Start-Process -FilePath $exe
    Write-Host 'DONE. Restart After Effects, then open Window > Datamosh to BPM.jsx' -ForegroundColor Green
    Write-Host 'Also turn on Allow Scripts to Write Files in Edit > Preferences > Scripting & Expressions.'
} catch {
    Write-Host "STOPPED: $($_.Exception.Message)" -ForegroundColor Red
}
