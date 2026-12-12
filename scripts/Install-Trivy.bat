@echo off
title IntegrityGuard - Install Trivy
cd /d "%~dp0"
echo.
echo Starting Trivy installer for IntegrityGuard...
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-Trivy.ps1"
set ERR=%ERRORLEVEL%
echo.
if %ERR% NEQ 0 (
    echo Something went wrong. Try running this file as Administrator, or use Settings - Security - Download for Windows.
    echo.
)
pause
exit /b %ERR%
