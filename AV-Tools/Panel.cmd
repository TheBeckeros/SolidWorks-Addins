@echo off
setlocal
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -STA -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0Panel\Plugin.ps1" Load
set "rc=%ERRORLEVEL%"
if not "%rc%"=="0" pause
exit /b %rc%
