Unicode True
!if /FileExists "${NSISDIR}\Stubs\zlib-amd64-unicode"
  Target amd64-unicode
!endif
RequestExecutionLevel user
SetCompressor zlib
!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"

!define APP_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\VolumeDesk"
!define APP_VERSION "0.2.0"
Name "VolumeDesk"
OutFile "..\dist\VolumeDesk-Windows-x64-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\VolumeDesk"
BrandingText "VolumeDesk  ${APP_VERSION}"
VIProductVersion "${APP_VERSION}.0"
VIAddVersionKey "ProductName" "VolumeDesk"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "FileDescription" "VolumeDesk for Windows x64 Setup"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "LegalCopyright" "VolumeDesk contributors"
ManifestDPIAware True
AllowSkipFiles off

!define MUI_ICON "..\src\VolumeDesk.ico"
!define MUI_UNICON "..\src\VolumeDesk.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "welcome.bmp"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Install VolumeDesk"
!define MUI_WELCOMEPAGE_TEXT "Browse mounted APFS and HFS+ volumes and copy files to and from your Windows PC.$\r$\n$\r$\nSetup adds VolumeDesk to your Start menu. For directly attached Mac disks, install a compatible filesystem driver separately.$\r$\n$\r$\nClose VolumeDesk before installing an update."
!define MUI_FINISHPAGE_RUN "$INSTDIR\VolumeDesk.exe"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!define MUI_UNCONFIRMPAGE_TEXT_TOP "Remove VolumeDesk from your account? Files you copied with VolumeDesk will stay in their destination folders."
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "VolumeDesk requires 64-bit Windows." /SD IDOK
    Abort
  ${EndIf}
  SetRegView 64
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_ICONSTOP "Install Microsoft .NET Framework 4.8 or newer, then run Setup again." /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Section "VolumeDesk"
  SetShellVarContext current
  SetRegView 64
  SetOutPath "$INSTDIR"
  ; Extract beside the installed executable. Replace it only after extraction succeeds.
  ClearErrors
  GetTempFileName $1 "$INSTDIR"
  IfErrors failed
  File "/oname=$1" "..\build\VolumeDesk.exe"
  System::Call 'kernel32::MoveFileExW(w r1, w "$INSTDIR\VolumeDesk.exe", i 1) i.r0'
  ${If} $0 == 0
    Delete "$1"
    MessageBox MB_ICONEXCLAMATION "Close VolumeDesk and run Setup again. Windows could not replace the application." /SD IDOK
    Abort
  ${EndIf}

  ClearErrors
  File "..\updates\VolumeDesk.Update.exe"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\VolumeDesk.lnk" "$INSTDIR\VolumeDesk.exe" "" "$INSTDIR\VolumeDesk.exe"
  WriteRegStr HKCU "${APP_KEY}" "DisplayName" "VolumeDesk"
  WriteRegStr HKCU "${APP_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${APP_KEY}" "DisplayIcon" "$INSTDIR\VolumeDesk.exe"
  WriteRegStr HKCU "${APP_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${APP_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${APP_KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegStr HKCU "${APP_KEY}" "URLInfoAbout" "https://github.com/gavinforsberg/VolumeDesk"
  WriteRegDWORD HKCU "${APP_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${APP_KEY}" "NoRepair" 1
  IfErrors failed
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${APP_KEY}" "EstimatedSize" $0
  Goto done
  failed:
    MessageBox MB_ICONSTOP "Setup could not finish registering VolumeDesk. Check the permissions on your local Programs folder and run Setup again." /SD IDOK
    Abort
  done:
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  SetRegView 64
  ClearErrors
  Delete "$INSTDIR\VolumeDesk.exe"
  ${If} ${Errors}
    MessageBox MB_ICONEXCLAMATION "Close VolumeDesk and run the uninstaller again." /SD IDOK
    Abort
  ${EndIf}
  Delete "$INSTDIR\VolumeDesk.Update.exe"
  Delete "$SMPROGRAMS\VolumeDesk.lnk"
  DeleteRegKey HKCU "${APP_KEY}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
