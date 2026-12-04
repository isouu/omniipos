@echo off
setlocal
cd /d "%~dp0"

set "APP_VERSION=%~1"
if "%APP_VERSION%"=="" set "APP_VERSION=1.0.0"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo [ERROR] .NET 8 SDK was not found in PATH.
    echo Install .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0 and try again.
    pause
    exit /b 1
)

echo Building OmniPOS v%APP_VERSION% single-file EXE and Windows Installer...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\publish-release.ps1" -Version "%APP_VERSION%"
if errorlevel 1 (
    echo.
    echo [FAILED] Build or tests failed. Review the output above.
    pause
    exit /b 1
)

echo.
echo [SUCCESS] Files created in "%~dp0artifacts\release\":
echo   - OmniPOS.exe                        (standalone single-file app, no DLL split)
echo   - OmniPOS-win-x64-%APP_VERSION%.zip          (contains strictly one OmniPOS.exe)
echo   - OmniPOS-Setup-win-x64-%APP_VERSION%.exe    (single-file Windows installer, if Inno Setup 6 is installed)
echo.
pause
