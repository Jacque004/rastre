@echo off
setlocal
cd /d "%~dp0"
set PATH=%ProgramFiles%\dotnet;%PATH%
echo Lancement RASTRE...
dotnet run --project Rastre.Client
if errorlevel 1 (
  echo.
  echo Echec du demarrage. Journal: %LOCALAPPDATA%\Rastre\startup.log
  pause
)
