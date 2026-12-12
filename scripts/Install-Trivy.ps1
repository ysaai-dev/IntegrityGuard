#Requires -Version 5.1
$ErrorActionPreference = 'Stop'

function Write-Step([string] $Message) {
    Write-Host ""
    Write-Host ">> $Message" -ForegroundColor Cyan
}

function Write-Ok([string] $Message) {
    Write-Host "   $Message" -ForegroundColor Green
}

function Write-Warn([string] $Message) {
    Write-Host "   $Message" -ForegroundColor Yellow
}

# Program Files is shared by Desktop and the service, and protected from ordinary-user writes.
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Step 'Administrator approval is required to install Trivy for Desktop and the Windows Agent.'
    $elevated = Start-Process -FilePath 'powershell.exe' -Verb RunAs -Wait -PassThru -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', ('"' + $PSCommandPath + '"'))
    exit $elevated.ExitCode
}
$machineProgramFiles = if ($env:ProgramW6432) { $env:ProgramW6432 } else { $env:ProgramFiles }
$installDir = Join-Path $machineProgramFiles 'Trivy'
$trivyExe = Join-Path $installDir 'trivy.exe'

Write-Host ""
Write-Host "IntegrityGuard - Install Trivy" -ForegroundColor White
Write-Host "This downloads Trivy once for vulnerability scanning on this PC." -ForegroundColor DarkGray
Write-Host ""

$bundledTrivy = Join-Path $PSScriptRoot 'Trivy/trivy.exe'
if (Test-Path -LiteralPath $bundledTrivy -PathType Leaf) {
    $installerSignature = Get-AuthenticodeSignature -LiteralPath $PSCommandPath
    $trivySignature = Get-AuthenticodeSignature -LiteralPath $bundledTrivy
    if ($installerSignature.Status -ne 'Valid' -or $trivySignature.Status -ne 'Valid' -or
        $installerSignature.SignerCertificate.Subject -ne $trivySignature.SignerCertificate.Subject) {
        throw 'The bundled Trivy executable did not match the trusted installer publisher.'
    }
    & $bundledTrivy --version
    if ($LASTEXITCODE -ne 0) { throw 'Windows could not run the signed Trivy executable.' }
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    Copy-Item -LiteralPath $bundledTrivy -Destination $trivyExe -Force
    & $trivyExe --version
    if ($LASTEXITCODE -ne 0) { throw 'Trivy was copied but did not pass its launch check.' }
    Write-Ok "Signed Trivy installed to: $trivyExe"
    Write-Host 'Close this window and update Trivy vulnerability data under IntegrityGuard > Settings > Security.'
    exit 0
}

if (Test-Path $trivyExe) {
    Write-Ok "Trivy is already installed here: $trivyExe"
    Write-Host ""
    Write-Host "Next: open IntegrityGuard, go to Settings, and click Refresh at the top." -ForegroundColor White
    exit 0
}

New-Item -ItemType Directory -Force -Path $installDir | Out-Null

# 2) GitHub release zip
Write-Step "Downloading Trivy for Windows from GitHub..."
$release = Invoke-RestMethod -Uri 'https://api.github.com/repos/aquasecurity/trivy/releases/latest' -Headers @{ 'User-Agent' = 'IntegrityGuard-Install-Trivy' }
$asset = $release.assets | Where-Object { $_.name -match 'Windows-64bit\.zip$' } | Select-Object -First 1
if (-not $asset) {
    throw 'Could not find a Windows-64bit.zip asset on the latest Trivy release.'
}

$zipPath = Join-Path $env:TEMP "trivy-$($release.tag_name)-win.zip"
Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zipPath -UseBasicParsing
# Verify the published GitHub asset digest before extracting or installing executable code.
if ($asset.digest -notmatch '^sha256:([a-fA-F0-9]{64})$') {
    throw 'GitHub did not supply a SHA-256 digest for this release asset. Installation stopped.'
}
$expectedHash = $Matches[1]
if ((Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash -ne $expectedHash) {
    throw 'Trivy download checksum mismatch. Installation stopped.'
}

$extractRoot = Join-Path $env:TEMP "trivy-extract-$([Guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Force -Path $extractRoot | Out-Null
Expand-Archive -LiteralPath $zipPath -DestinationPath $extractRoot -Force

$found = Get-ChildItem -Path $extractRoot -Filter 'trivy.exe' -Recurse -File -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $found) {
    throw 'Download succeeded but trivy.exe was not found inside the zip.'
}

Copy-Item -Force $found.FullName $trivyExe
Remove-Item -LiteralPath $zipPath -Force -ErrorAction SilentlyContinue
$resolvedExtract = [IO.Path]::GetFullPath($extractRoot)
$resolvedTemp = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\') + '\'
if (-not $resolvedExtract.StartsWith($resolvedTemp, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unexpected extraction cleanup path.' }
Remove-Item -LiteralPath $resolvedExtract -Recurse -Force -ErrorAction SilentlyContinue

Write-Ok "Trivy installed to: $trivyExe"
Write-Host ""
Write-Host "Next steps:" -ForegroundColor White
Write-Host "  1. Open IntegrityGuard" -ForegroundColor White
Write-Host "  2. Settings -> click Refresh at the top" -ForegroundColor White
Write-Host "  3. Settings -> Security -> under Trivy, click Update once (internet required)" -ForegroundColor White
Write-Host ""
