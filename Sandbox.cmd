@echo off
setlocal
pushd "%~dp0" || exit /b 1
if not exist "%SystemRoot%\System32\WindowsSandbox.exe" (
  echo Enable Windows Sandbox under Turn Windows features on or off, then restart.
  goto failed
)
if not exist "build\VolumeDesk.exe" call Build.cmd
if not exist "build\VolumeDesk.exe" goto failed
if not exist "sandbox\app\" mkdir "sandbox\app"
copy /y "build\VolumeDesk.exe" "sandbox\app\VolumeDesk.exe" >nul || goto failed
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $doc=[xml](Get-Content -Raw -LiteralPath 'tools\Sandbox.template.xml'); $doc.Configuration.MappedFolders.MappedFolder.HostFolder=(Resolve-Path -LiteralPath 'sandbox\app').Path; $doc.Save((Join-Path (Get-Location).Path 'sandbox\VolumeDesk.wsb'))"
if errorlevel 1 goto failed
start "" "%SystemRoot%\System32\WindowsSandbox.exe" "%CD%\sandbox\VolumeDesk.wsb"
popd
exit /b 0

:failed
pause
popd
exit /b 1
