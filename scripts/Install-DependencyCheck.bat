@echo off
title IntegrityGuard - Install Dependency-Check
cd /d "%~dp0"
echo.
echo Starting Dependency-Check installer for IntegrityGuard...
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-DependencyCheck.ps1"
set ERR=%ERRORLEVEL%
echo.
if %ERR% NEQ 0 (
    echo Something went wrong. Try running as Administrator, or see Settings - Security.
    echo.
)
pause
exit /b %ERR%
