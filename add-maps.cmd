@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0add-maps.ps1" %*
pause
