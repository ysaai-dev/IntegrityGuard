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

Write-Host 'Installing Semgrep and a shared Python runtime for Desktop and the Windows Agent...'
$uvRoot = Join-Path $toolRoot 'uv'
$uvExe = Join-Path $uvRoot 'uv.exe'
if (-not (Test-Path -LiteralPath $uvExe)) {
    $release = Invoke-RestMethod 'https://api.github.com/repos/astral-sh/uv/releases/latest' -Headers @{'User-Agent'='IntegrityGuard-Install-Semgrep'}
    $asset = $release.assets | Where-Object { $_.name -eq 'uv-x86_64-pc-windows-msvc.zip' } | Select-Object -First 1
    if (-not $asset) { throw 'uv Windows archive was not found.' }
    $zip = Join-Path $stage 'uv.zip'
    Get-VerifiedArchive $asset $zip
    New-Item -ItemType Directory -Force -Path $uvRoot | Out-Null
    Expand-Archive -LiteralPath $zip -DestinationPath $uvRoot -Force
}
# Keep both Python and the complete tool environment outside any user's profile.
$env:UV_PYTHON_INSTALL_DIR = Join-Path $toolRoot 'Python'
$env:UV_PYTHON_BIN_DIR = Join-Path $toolRoot 'PythonBin'
$env:UV_TOOL_DIR = Join-Path $toolRoot 'SemgrepEnvironments'
$env:UV_TOOL_BIN_DIR = Join-Path $toolRoot 'Semgrep\Scripts'
# Use one managed-Python selector; uv rejects combining this environment option with --managed-python.
Remove-Item Env:UV_PYTHON_PREFERENCE -ErrorAction SilentlyContinue
$previousErrorAction = $ErrorActionPreference
try {
    # Windows PowerShell turns redirected native stderr into error records.
    $ErrorActionPreference = 'Continue'
    $installOutput = & $uvExe tool install semgrep --python 3.12 --managed-python --force 2>&1
    $installExitCode = $LASTEXITCODE
} finally {
    $ErrorActionPreference = $previousErrorAction
}
if ($installExitCode -ne 0 -and ($installOutput -join "`n") -match '(?i)Application Control policy has blocked|\bos error 4551\b') {
    Write-Host 'Windows blocked the Python runtime Semgrep needs. Semgrep setup could not finish.' -ForegroundColor Yellow
    Write-Host 'Return to IntegrityGuard and use any scanners marked Ready. If you need Semgrep, contact your IT administrator or IntegrityGuard support and mention error 4551.'
    exit $installExitCode
}
$installOutput | ForEach-Object { Write-Host $_ }
if ($installExitCode -ne 0) { throw 'Semgrep installation failed.' }
$semgrepExe = Join-Path $env:UV_TOOL_BIN_DIR 'semgrep.exe'
if (-not (Test-Path -LiteralPath $semgrepExe)) { throw 'Semgrep executable was not created.' }
& $semgrepExe --version
if ($LASTEXITCODE -ne 0) { throw 'Semgrep was installed but its version check failed.' }
Write-Host "Semgrep installed for Desktop and Agent: $semgrepExe"
Write-Host 'Close this window and check Semgrep status under IntegrityGuard > Settings > Security.'
