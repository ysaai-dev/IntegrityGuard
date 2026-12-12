@echo off
title IntegrityGuard - Install Semgrep
cd /d "%~dp0"
echo.
echo Starting Semgrep installer for IntegrityGuard...
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-Semgrep.ps1"
set ERR=%ERRORLEVEL%
echo.
if %ERR% NEQ 0 (
    echo Semgrep setup did not complete. See the message above.
    echo.
)
pause
exit /b %ERR%
