@echo off
setlocal
if not "%~1"=="" goto original
echo 1. Disable CrewOps
echo 2. Enable CrewOps
echo 3. Exit
choice /c 123 /n /m "CrewOps [1/2/3]? "
if errorlevel 3 exit /b
if errorlevel 2 goto enable
if not errorlevel 1 exit /b
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0CrewOps.ps1" -Action Disable
goto done
:enable
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0CrewOps.ps1" -Action Enable
goto done
:original
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0CrewOps.ps1" -Action Disable -Original "%~f1"
:done
set "result=%errorlevel%"
pause
exit /b %result%
