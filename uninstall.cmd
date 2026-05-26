@echo off
setlocal

if exist "%~dp0dist\FolderSorting.exe" (
    "%~dp0dist\FolderSorting.exe" uninstall
) else (
    dotnet run --project "%~dp0src\FolderSorting\FolderSorting.csproj" -- uninstall
)

if errorlevel 1 (
    echo.
    echo 卸载失败，请查看上方错误。
    pause
    exit /b 1
)

echo.
echo 卸载完成。
pause
