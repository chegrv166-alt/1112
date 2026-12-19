@echo off
setlocal
cd /d "%~dp0"
if exist "bin\Oprich.exe" if exist "bin\0.11.1-inquests.ok" goto ready
call build.cmd
if errorlevel 1 (
  pause
  exit /b 1
)
:ready
start "" "%~dp0bin\Oprich.exe"
