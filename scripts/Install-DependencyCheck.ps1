#Requires -Version 5.1
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host 'Administrator approval is required to install for Desktop and the Windows Agent.'
    $child = Start-Process powershell.exe -Verb RunAs -Wait -PassThru -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $PSCommandPath + '"'))
    exit $child.ExitCode
}
$machineProgramFiles = if ($env:ProgramW6432) { $env:ProgramW6432 } else { $env:ProgramFiles }
$toolRoot = Join-Path $machineProgramFiles 'IntegrityGuard\Tools'
function Get-VerifiedArchive($Asset, $Path) {
    if ($Asset.digest -notmatch '^sha256:([a-fA-F0-9]{64})$') { throw 'Release asset has no SHA-256 digest; installation stopped.' }
    $expected = $Matches[1]
    Invoke-WebRequest -Uri $Asset.browser_download_url -OutFile $Path -UseBasicParsing
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $expected) { throw 'Download checksum mismatch; installation stopped.' }
}
$stage = Join-Path $env:TEMP ('IntegrityGuard-tools-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $stage | Out-Null

Write-Host 'Installing Dependency-Check and a shared Java runtime for Desktop and Agent...'
$javaRoot = Join-Path $toolRoot 'OpenJDK'
$javaExe = Get-ChildItem -LiteralPath $javaRoot -Filter java.exe -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.Directory.Name -eq 'bin' } | Select-Object -First 1
if (-not $javaExe) {
    $packages = Invoke-RestMethod 'https://api.adoptium.net/v3/assets/latest/17/hotspot?architecture=x64&image_type=jdk&os=windows&vendor=eclipse'
    $package = $packages[0].binary.package
    if ($package.checksum -notmatch '^[a-fA-F0-9]{64}$') { throw 'Java package has no SHA-256 checksum.' }
    $javaZip = Join-Path $stage 'java.zip'
    Invoke-WebRequest -Uri $package.link -OutFile $javaZip -UseBasicParsing
    if ((Get-FileHash -LiteralPath $javaZip -Algorithm SHA256).Hash -ne $package.checksum) { throw 'Java download checksum mismatch.' }
    New-Item -ItemType Directory -Force -Path $javaRoot | Out-Null
    $javaExtract = Join-Path $stage 'java'
    Expand-Archive -LiteralPath $javaZip -DestinationPath $javaExtract -Force
    $javaStaged = Get-ChildItem -LiteralPath $javaExtract -Filter java.exe -Recurse -File | Where-Object { $_.Directory.Name -eq 'bin' } | Select-Object -First 1
    if (-not $javaStaged) { throw 'Java archive contains no runtime.' }
    Get-ChildItem -LiteralPath $javaStaged.Directory.Parent.FullName | Copy-Item -Destination $javaRoot -Recurse -Force
    $javaExe = Get-ChildItem -LiteralPath $javaRoot -Filter java.exe -Recurse -File | Where-Object { $_.Directory.Name -eq 'bin' } | Select-Object -First 1
}
if (-not $javaExe) { throw 'Java runtime executable was not found.' }
$env:JAVA_HOME = $javaExe.Directory.Parent.FullName
$release = Invoke-RestMethod 'https://api.github.com/repos/dependency-check/DependencyCheck/releases/latest' -Headers @{'User-Agent'='IntegrityGuard-Install-DependencyCheck'}
$asset = $release.assets | Where-Object { $_.name -match '^dependency-check-.*-release.zip$' } | Select-Object -First 1
if (-not $asset) { throw 'Dependency-Check release archive was not found.' }
$zip = Join-Path $stage 'dependency-check.zip'
Get-VerifiedArchive $asset $zip
$extract = Join-Path $stage 'dc'
Expand-Archive -LiteralPath $zip -DestinationPath $extract -Force
$bat = Get-ChildItem -LiteralPath $extract -Filter dependency-check.bat -Recurse -File | Select-Object -First 1
if (-not $bat) { throw 'Dependency-Check launcher was not found in the archive.' }
$sourceRoot = $bat.Directory.Parent.FullName
$installRoot = Join-Path $toolRoot 'DependencyCheck'
New-Item -ItemType Directory -Force -Path $installRoot | Out-Null
Get-ChildItem -LiteralPath $sourceRoot | Copy-Item -Destination $installRoot -Recurse -Force
$installedBat = Join-Path $installRoot 'bin\dependency-check.bat'
& $installedBat --version
if ($LASTEXITCODE -ne 0) { throw 'Dependency-Check was installed but its Java/version check failed.' }
Write-Host "Dependency-Check installed for Desktop and Agent: $installedBat"
Write-Host "Java runtime: $($javaExe.FullName)"
Write-Host 'Close this window, then save an NVD API key and select Update in IntegrityGuard > Settings > Security.'
