# Exercise the per-user setup on a clean Windows account.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$setup = Join-Path $root 'dist\VolumeDesk-Windows-x64-Setup.exe'
$program = Join-Path $root 'build\VolumeDesk.exe'
$folder = Join-Path $env:LOCALAPPDATA 'Programs\VolumeDesk'
$app = Join-Path $folder 'VolumeDesk.exe'
$uninstall = Join-Path $folder 'Uninstall.exe'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'VolumeDesk.lnk'
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\VolumeDesk'

if ((Test-Path $folder) -or (Test-Path $shortcut) -or (Test-Path $key)) {
    throw 'Use a fresh Windows account for the installer test. VolumeDesk is already present.'
}

function Invoke-VolumeDeskSetup([string] $Path) {
    $process = Start-Process -FilePath $Path -ArgumentList '/S' -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        throw "Setup exit code $($process.ExitCode) for $Path"
    }
}

Invoke-VolumeDeskSetup $setup
if (!(Test-Path $shortcut) -or !(Test-Path $uninstall)) {
    throw 'Missing Start menu shortcut or uninstaller.'
}
$target = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut).TargetPath
if ($target -ne $app) { throw "Unexpected shortcut target $target" }
$registration = Get-ItemProperty -LiteralPath $key
if ($registration.DisplayName -ne 'VolumeDesk' -or $registration.InstallLocation -ne $folder) {
    throw 'Installed apps registration is incomplete.'
}

# Test a second install over the same files before launching the installed app.
Invoke-VolumeDeskSetup $setup
if ((Get-FileHash -LiteralPath $app).Hash -ne (Get-FileHash -LiteralPath $program).Hash) {
    throw 'The installed application differs from the build.'
}
$process = Start-Process -FilePath $target -PassThru
try {
    $deadline = (Get-Date).AddSeconds(20)
    do {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) { throw 'VolumeDesk exited during launch.' }
    } until ($process.MainWindowTitle -eq 'VolumeDesk' -or (Get-Date) -gt $deadline)
    if ($process.MainWindowTitle -ne 'VolumeDesk') { throw 'The main window did not open.' }
    if (!$process.CloseMainWindow() -or !$process.WaitForExit(10000)) {
        throw 'The main window did not close.'
    }
} finally {
    if (!$process.HasExited) { $process.Kill() }
}

$sentinel = Join-Path $folder 'keep-me.txt'
Set-Content -LiteralPath $sentinel -Value 'preserve'
Invoke-VolumeDeskSetup $uninstall
foreach ($item in @($app, $uninstall, $shortcut, $key)) {
    if (Test-Path -LiteralPath $item) { throw "Uninstall left $item" }
}
if ((Get-Content -LiteralPath $sentinel) -ne 'preserve') { throw 'An unrelated file changed.' }
Remove-Item -LiteralPath $sentinel
[IO.Directory]::Delete($folder)
Write-Output 'Install, reinstall, shortcut, launch, exit and removal passed.'
