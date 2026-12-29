Unicode True
!include "MUI2.nsh"
!include "x64.nsh"
!if "${FOLDER}" == "VTVL Tools"
  !error "Use the per-application .nsi entry point; shared installation is unsafe."
!endif
!if "${APP}" == "VTVLAppBatchTool"
!define VERSION "0.3.3"
!else
!define VERSION "0.2.9"
!endif
!define DIST "..\artifacts\${VERSION}"
Name "VTVL – ${TITLE}"
OutFile "${DIST}\${APP}-Setup.exe"
InstallDir "$PROGRAMFILES64\${FOLDER}"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
!define MUI_ICON "..\assets\vtvl.ico"
!define MUI_UNICON "..\assets\vtvl.ico"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileDescription" "VTVL – ${TITLE}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "VTVL Tools"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Vietnamese"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Cần Windows 64 bit."
    Abort
  ${EndIf}
  StrCpy $INSTDIR "$PROGRAMFILES64\${FOLDER}"
FunctionEnd

!macro WaitClosed
  StrCpy $1 0
  retry:
  IfFileExists "$INSTDIR\${APP}.exe" 0 done
  System::Call 'kernel32::CreateFileW(w "$INSTDIR\${APP}.exe", i 0x40000000, i 0, p 0, i 3, i 0, p 0) p.r0'
  StrCmp $0 -1 locked
  System::Call 'kernel32::CloseHandle(p r0)'
  Goto done
  locked:
  Sleep 500
  IntOp $1 $1 + 1
  IntCmp $1 30 timeout retry timeout
  timeout:
  MessageBox MB_ICONSTOP "Ứng dụng còn mở hoặc không có quyền ghi. Đóng VTVL và chạy lại."
  SetErrorLevel 2
  Abort
  done:
!macroend

Section "Ứng dụng"
  !insertmacro WaitClosed
  SetOutPath "$INSTDIR"
  File "${DIST}\${APP}-win-x64\${APP}.exe"
  File "..\src\${APP}\README.md"
  SetOutPath "$INSTDIR\ui"
  File "${DIST}\${APP}-win-x64\ui\app.js"
  File "${DIST}\${APP}-win-x64\ui\index.html"
  File "${DIST}\${APP}-win-x64\ui\styles.css"
  File "${DIST}\${APP}-win-x64\ui\logo.png"
  SetOutPath "$INSTDIR"
  ; The 0.2.4 release used a shared folder and a shorter password shortcut.
  ; Never run its shared uninstaller or remove files used by the other app.
  ReadRegStr $2 HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP}" "UninstallString"
  ${If} $2 == '"$PROGRAMFILES64\VTVL Tools\Uninstall.exe"'
    !if "${APP}" == "PasswordResetTool"
      Delete "$DESKTOP\VTVL – Đổi mật khẩu.lnk"
      Delete "$SMPROGRAMS\VTVL Tools\Đổi mật khẩu.lnk"
    !else
      Delete "$SMPROGRAMS\VTVL Tools\Xử lý hồ sơ.lnk"
    !endif
    RMDir "$SMPROGRAMS\VTVL Tools"
  ${EndIf}
  CreateShortCut "$DESKTOP\VTVL – ${TITLE}.lnk" "$INSTDIR\${APP}.exe"
  CreateDirectory "$SMPROGRAMS\${FOLDER}"
  CreateShortCut "$SMPROGRAMS\${FOLDER}\${TITLE}.lnk" "$INSTDIR\${APP}.exe"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP}" "DisplayName" "VTVL – ${TITLE}"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
SectionEnd

Section "Uninstall"
  StrCmp $INSTDIR "$PROGRAMFILES64\${FOLDER}" +2
  Abort
  !insertmacro WaitClosed
  Delete "$DESKTOP\VTVL – ${TITLE}.lnk"
  Delete "$SMPROGRAMS\${FOLDER}\${TITLE}.lnk"
  RMDir "$SMPROGRAMS\${FOLDER}"
  Delete "$INSTDIR\${APP}.exe"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\ui\app.js"
  Delete "$INSTDIR\ui\index.html"
  Delete "$INSTDIR\ui\styles.css"
  Delete "$INSTDIR\ui\logo.png"
  RMDir "$INSTDIR\ui"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP}"
SectionEnd
