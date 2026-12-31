@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The .NET Framework 4.8 C# compiler for Windows x64 is required.
  goto failed
)

if not exist "build\" mkdir "build"
"%CSC%" /nologo /platform:x64 /target:winexe /optimize+ /codepage:65001 /win32manifest:src\app.manifest /win32icon:src\VolumeDesk.ico /resource:src\VolumeDesk.ico,VolumeDesk.VolumeDesk.ico /out:build\VolumeDesk.exe /reference:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll src\*.cs
if errorlevel 1 goto failed
echo Built "%CD%\build\VolumeDesk.exe"
if /i "%~1"=="test" goto test
if /i "%~1"=="setup" goto test
goto done

:test
"%CSC%" /nologo /platform:x64 /target:exe /codepage:65001 /out:build\TransferChecks.exe /reference:System.dll,System.Core.dll src\Transfer.cs tests\TransferChecks.cs
if errorlevel 1 goto failed
"build\TransferChecks.exe"
if errorlevel 1 goto failed
if /i "%~1"=="test" goto done

powershell.exe -NoProfile -ExecutionPolicy Bypass -File updates\release.ps1 Build
if errorlevel 1 goto failed
set "NSIS=makensis.exe"
if exist "%ProgramFiles%\NSIS\makensis.exe" set "NSIS=%ProgramFiles%\NSIS\makensis.exe"
if exist "%ProgramFiles(x86)%\NSIS\makensis.exe" set "NSIS=%ProgramFiles(x86)%\NSIS\makensis.exe"
if not exist "dist\" mkdir "dist"
"%NSIS%" /V3 tools\installer.nsi
if errorlevel 1 goto failed
echo Built "%CD%\dist\VolumeDesk-Windows-x64-Setup.exe"
:done
popd
exit /b 0

:failed
if not defined CI pause
popd
exit /b 1
