@echo off
set "CSC="
for %%F in (Framework64 Framework) do (
  if exist "%WINDIR%\Microsoft.NET\%%F\v4.0.30319\csc.exe" if not defined CSC set "CSC=%WINDIR%\Microsoft.NET\%%F\v4.0.30319\csc.exe"
)
if not defined CSC (
  echo csc.exe bulunamadi. .NET Framework 4 gerekli.
  pause
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /out:"%~dp0Crosshair.exe" "%~dp0Crosshair.cs"
if errorlevel 1 (echo Derleme hatasi. & pause & exit /b 1)
echo Tamam: %~dp0Crosshair.exe
pause
