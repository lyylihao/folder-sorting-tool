@echo off
setlocal EnableExtensions

chcp 65001 >nul
cd /d "%~dp0"

set "ROOT=%~dp0"
set "LOG=%TEMP%\FolderSorting-install.log"

echo FolderSorting install started. > "%LOG%"
echo Root: "%ROOT%" >> "%LOG%"
echo. >> "%LOG%"

where powershell.exe >nul 2>nul
if errorlevel 1 (
    echo.
    echo PowerShell was not found. Details:
    type "%LOG%"
    pause
    exit /b 1
)

powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%ROOT%scripts\build-release.ps1" >> "%LOG%" 2>&1
if errorlevel 1 goto build_failed

if not exist "%ROOT%dist\FolderSorting.exe" goto exe_missing

"%ROOT%dist\FolderSorting.exe" install >> "%LOG%" 2>&1
if errorlevel 1 goto install_failed

type "%LOG%"
echo.
echo Install completed.
pause
exit /b 0

:build_failed
echo.
echo Build failed. Details:
type "%LOG%"
pause
exit /b 1

:exe_missing
echo.
echo Build completed but dist\FolderSorting.exe was not found. Details:
type "%LOG%"
pause
exit /b 1

:install_failed
echo.
echo Install failed. Details:
type "%LOG%"
pause
exit /b 1
