@echo off
setlocal
cd /d "%~dp0"

if not exist "src\MOTI.Desktop\MOTI.Desktop.csproj" (
  echo Please right-click the ZIP file, choose "Extract All", and run this from the extracted folder.
  goto end
)

dotnet --list-sdks 2>nul | findstr /b "10." >nul
if errorlevel 1 (
  echo The .NET 10 SDK was not found.
  echo Type this in PowerShell, then close this window and run run.cmd again:
  echo.
  echo     winget install Microsoft.DotNet.SDK.10
  goto end
)

echo Building Jarvis, please wait...
dotnet build "src\MOTI.Desktop\MOTI.Desktop.csproj" -c Release > build-log.txt 2>&1
if errorlevel 1 (
  type build-log.txt
  echo.
  echo The build failed. If Jarvis is already running, exit it and try again.
  echo Otherwise send the file build-log.txt from this folder.
  goto end
)

start "" "src\MOTI.Desktop\bin\Release\net10.0-windows\Jarvis.exe"
exit /b 0

:end
echo.
pause
