# Downloads what the datamosher needs, once, into one folder. No admin, nothing installed system-wide.
# To remove it, delete %LOCALAPPDATA%\beat-datamosh
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$nodeUrl = 'https://nodejs.org/dist/v22.24.0/win-x64/node.exe'
$nodeHash = 'f691be7921d1e32d13307f3ed4ef16958d2ea36b69586c5a51043cbd220ca825'
$ffUrl = 'https://www.gyan.dev/ffmpeg/builds/packages/ffmpeg-9.1-essentials_build.zip'
$ffHash = 'b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd'
$ffLatest = 'https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip'

function Save-File($url, $file, $hash) {
    $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
    if ($curl) {
        & $curl.Source -L --fail --retry 3 --progress-bar -o $file $url
        if ($LASTEXITCODE -ne 0) { throw "Download failed: $url" }
    } else {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $file
    }
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $hash) {
        Remove-Item -LiteralPath $file -Force
        throw "The download didn't match its checksum, so it was deleted: $url"
    }
}

try {
    $dir = Join-Path $env:LOCALAPPDATA 'beat-datamosh'
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    $node = Join-Path $dir 'node.exe'
    $ffmpeg = Join-Path $dir 'ffmpeg.exe'
    if (-not (Test-Path -LiteralPath $node)) {
        Write-Host 'First run only. Getting Node.js (83 MB)...'
        $part = Join-Path $dir 'node.part'
        Save-File $nodeUrl $part $nodeHash
        Move-Item -LiteralPath $part -Destination $node -Force
    }
    # An FFmpeg already on your PATH is used as it is, so there's nothing to download.
    $mine = Get-Command ffmpeg.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    $ready = $false
    if ($mine) { $can = (& $mine.Source -hide_banner -encoders) -join "`n"; $ready = $can.Contains(' mpeg4 ') -and $can.Contains(' libx264 ') -and $can.Contains(' aac ') }
    if (-not $ready -and -not (Test-Path -LiteralPath $ffmpeg)) {
        Write-Host 'First run only. Getting FFmpeg (114 MB)...'
        $zip = Join-Path $dir 'ffmpeg.zip'
        try { Save-File $ffUrl $zip $ffHash }
        catch {
            Write-Host 'That version has moved. Trying the latest one...'
            $sum = Join-Path $dir 'ffmpeg.sha256'
            Invoke-WebRequest -UseBasicParsing -Uri "$ffLatest.sha256" -OutFile $sum
            $latestHash = ([IO.File]::ReadAllText($sum)).Trim().Split(' ')[0]
            Remove-Item -LiteralPath $sum -Force
            Save-File $ffLatest $zip $latestHash
        }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $archive = [IO.Compression.ZipFile]::OpenRead($zip)
        try {
            $entry = $archive.Entries | Where-Object { $_.FullName -like '*/bin/ffmpeg.exe' } | Select-Object -First 1
            if (-not $entry) { throw 'ffmpeg.exe was not in the download.' }
            $part = Join-Path $dir 'ffmpeg.part'
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $part, $true)
        } finally { $archive.Dispose() }
        Move-Item -LiteralPath $part -Destination $ffmpeg -Force
        Remove-Item -LiteralPath $zip -Force
    }
    exit 0
} catch {
    Write-Host "STOPPED: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
