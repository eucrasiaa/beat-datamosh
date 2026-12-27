$ErrorActionPreference = 'Stop'
try {
    $repo = Split-Path -Parent $PSScriptRoot
    $menu = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Vegas Script Menu'
    $tool = Join-Path $menu 'beat-datamosh'
    New-Item -ItemType Directory -Path $tool -Force | Out-Null
    foreach ($name in 'Datamosh to BPM.cs', 'Datamosh to BPM.cs.config') { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $menu -Force }
    Copy-Item -LiteralPath (Join-Path $repo 'datamosh.mjs') -Destination $tool -Force
    Write-Host "Installed in $menu"
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repo 'tools\get-tools.ps1')
    if ($LASTEXITCODE -ne 0) { throw 'The first-run download did not finish. Check your internet and try again.' }
    $node = Join-Path $env:LOCALAPPDATA 'beat-datamosh\node.exe'
    $env:BEAT_DATAMOSH = Join-Path $tool 'datamosh.mjs'
    & $node -e "import(require('url').pathToFileURL(process.env.BEAT_DATAMOSH)).then(m => console.log('FFmpeg found at ' + m.findFfmpeg())).catch(e => console.log(e.message))"
    Write-Host 'DONE. In VEGAS, select a clip and go to Tools > Scripting > Datamosh to BPM. Restart VEGAS or use Rescan Script Menu Folder if it is not there.' -ForegroundColor Green
} catch {
    Write-Host "STOPPED: $($_.Exception.Message)" -ForegroundColor Red
}
