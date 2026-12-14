@echo off
setlocal
cd /d "%~dp0"
if not exist "bin\Oprich.exe" (
  call build.cmd
  if errorlevel 1 (
    pause
    exit /b 1
  )
)
start "" "%~dp0bin\Oprich.exe"
