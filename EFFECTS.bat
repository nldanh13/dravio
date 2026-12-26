@echo off
setlocal
powershell.exe -NoLogo -NoProfile -STA -ExecutionPolicy Bypass -File "%~dp0tools\windows\dev.ps1" -Action EFFECTS
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" echo Launcher failed. Review the message above.
pause
exit /b %RESULT%
