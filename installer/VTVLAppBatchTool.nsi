Unicode True
Name "VTVL – Desktop App Batch Tool"
OutFile "..\\artifacts\\VTVLAppBatchTool-Setup.exe"
InstallDir "$PROGRAMFILES64\\VTVL App Batch Tool"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
VIProductVersion "0.1.10.0"
VIAddVersionKey /LANG=1033 "ProductVersion" "0.1.10"
VIAddVersionKey /LANG=1033 "FileDescription" "Công cụ xử lý hồ sơ VTVL"
VIAddVersionKey /LANG=1033 "FileVersion" "0.1.10"
Page directory
Page instfiles
Section "Ứng dụng" SecApp
  SetOutPath "$INSTDIR"
  File /r /x *.pdb "..\\artifacts\\VTVLAppBatchTool-win-x64\\*.*"
  File "..\\src\\VTVLAppBatchTool\\README.md"
  CreateShortCut "$DESKTOP\\VTVL – Desktop App Batch Tool.lnk" "$INSTDIR\\VTVLAppBatchTool.exe"
  CreateDirectory "$SMPROGRAMS\\VTVL App Batch Tool"
  CreateShortCut "$SMPROGRAMS\\VTVL App Batch Tool\\VTVL Desktop App Batch Tool.lnk" "$INSTDIR\\VTVLAppBatchTool.exe"
  WriteUninstaller "$INSTDIR\\Uninstall.exe"
SectionEnd
Section "Uninstall"
  Delete "$DESKTOP\\VTVL – Desktop App Batch Tool.lnk"
  Delete "$SMPROGRAMS\\VTVL App Batch Tool\\VTVL Desktop App Batch Tool.lnk"
  RMDir "$SMPROGRAMS\\VTVL App Batch Tool"
  RMDir /r "$INSTDIR"
SectionEnd
