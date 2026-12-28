Unicode True
Name "VTVL – Đổi mật khẩu hàng loạt"
OutFile "..\\artifacts\\PasswordResetTool-Setup.exe"
InstallDir "$PROGRAMFILES64\\VTVL Password Reset Tool"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
VIProductVersion "0.1.10.0"
VIAddVersionKey /LANG=1033 "ProductVersion" "0.1.10"
VIAddVersionKey /LANG=1033 "FileDescription" "Công cụ đổi mật khẩu VTVL"
VIAddVersionKey /LANG=1033 "FileVersion" "0.1.10"

Page directory
Page instfiles

Section "Ứng dụng" SecApp
  SetOutPath "$INSTDIR"
  File /r /x *.pdb "..\\artifacts\\PasswordResetTool-win-x64\\*.*"
  File "..\\src\\PasswordResetTool\\README.md"
  CreateDirectory "$INSTDIR\\logs"
  CreateShortCut "$DESKTOP\\VTVL – Đổi mật khẩu hàng loạt.lnk" "$INSTDIR\\PasswordResetTool.exe"
  CreateDirectory "$SMPROGRAMS\\VTVL Password Reset Tool"
  CreateShortCut "$SMPROGRAMS\\VTVL Password Reset Tool\\Đổi mật khẩu hàng loạt.lnk" "$INSTDIR\\PasswordResetTool.exe"
  WriteUninstaller "$INSTDIR\\Uninstall.exe"
SectionEnd

Section "Uninstall"
  Delete "$DESKTOP\\VTVL – Đổi mật khẩu hàng loạt.lnk"
  Delete "$SMPROGRAMS\\VTVL Password Reset Tool\\Đổi mật khẩu hàng loạt.lnk"
  RMDir "$SMPROGRAMS\\VTVL Password Reset Tool"
  RMDir /r "$INSTDIR"
SectionEnd
