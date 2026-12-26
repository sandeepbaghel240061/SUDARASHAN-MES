@echo off
rem Double-click launcher: mes-tools.cmd start | stop | restart | status | health | open | shortcuts
set "ACTION=%~1"
if "%ACTION%"=="" set "ACTION=status"
if /I "%ACTION%"=="start"     powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Start-All.ps1" -OpenBrowser
if /I "%ACTION%"=="stop"      powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Stop-All.ps1"
if /I "%ACTION%"=="restart"   powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Restart-All.ps1" -OpenBrowser
if /I "%ACTION%"=="status"    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Status.ps1"
if /I "%ACTION%"=="open"      powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Open-Apps.ps1"
if /I "%ACTION%"=="health"    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Health-Check.ps1"
if /I "%ACTION%"=="shortcuts" powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Create-Shortcuts.ps1"
pause
