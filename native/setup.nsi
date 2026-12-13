Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
!include "WinVer.nsh"
!include "x64.nsh"
!define APP "Luna 1.0 Beta 3"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\LunaNativeBeta"
!define ENGINE "Software\Rime\Weasel"
!define HOME "$LOCALAPPDATA\Programs\LunaNativeBeta"
!define MUI_ICON "src\moon.ico"
!define MUI_UNICON "src\moon.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEFINISHPAGE_BITMAP "out\wizard.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP_STRETCH FitControl
!define MUI_WELCOMEPAGE_BGCOLOR "FFFFFF"
Name "${APP}"
OutFile "out\LunaSetup.exe"
RequestExecutionLevel user
ManifestDPIAware true
SetCompressor /SOLID lzma
SetCompressorDictSize 32
CRCCheck force
BrandingText "Luna   /   1.0 Beta 3   •   x64"
VIProductVersion "1.0.0.3"
VIAddVersionKey "ProductName" "Luna"
VIAddVersionKey "FileDescription" "Luna 1.0 Beta 3 Offline Setup"
VIAddVersionKey "FileVersion" "1.0.0.3"
VIAddVersionKey "LegalCopyright" "LunaIME"
!define MUI_WELCOMEPAGE_TITLE "安装 Luna 输入法"
!define MUI_WELCOMEPAGE_TEXT "Windows x64    /    离线安装$\r$\n$\r$\n首次安装小狼毫（Weasel 0.17.4）时，Windows 会请求管理员权限。$\r$\n$\r$\n已有小狼毫时，Luna 将使用独立词库，暂时切换当前账户的输入方案。卸载后恢复原目录。$\r$\n$\r$\n请先结束正在进行的中文输入。"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "Luna 已就绪"
!define MUI_FINISHPAGE_TEXT "按 Win + 空格，选择 Luna 或小狼毫。$\r$\n$\r$\n按 Shift 切换中英文。$\r$\n$\r$\n点击通知区域的月牙即可打开设置。如果键盘尚未出现，请注销并重新登录。"
!insertmacro MUI_PAGE_FINISH
!define MUI_UNCONFIRMPAGE_TEXT_TOP "卸载 Luna 并恢复原来的 Rime 目录。个人词库和系统共用的小狼毫将保留。请先关闭 Luna 设置。"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"
Var verifyOnly
Var engine
Function .onInit
  StrCpy $INSTDIR "${HOME}"
  ${GetParameters} $0
  ClearErrors
  ${GetOptions} $0 "/VERIFYONLY" $1
  IfErrors normal
    StrCpy $verifyOnly 1
    SetSilent silent
    InitPluginsDir
    StrCpy $INSTDIR "$PLUGINSDIR\verify"
    Return
  normal:
  IfSilent blocked interactive

  blocked:
    SetErrorLevel 2
    Abort
  interactive:
  ${IfNot} ${IsNativeAMD64}
    MessageBox MB_ICONSTOP "此版本仅支持 Windows x64。"
    Abort
  ${EndIf}
  ${IfNot} ${AtLeastWin10}
    MessageBox MB_ICONSTOP "需要 Windows 10 或更高版本。"
    Abort
  ${EndIf}
  IfFileExists "$INSTDIR\*.*" conflict
  IfFileExists "$SMSTARTUP\Luna 托盘.lnk" oldTray
  FindWindow $0 "LunaIME.Tray.4E215217" "Luna"
  StrCmp $0 0 checkEngine oldTray
  oldTray:
    MessageBox MB_ICONSTOP "请在旧版 Luna 设置中关闭开机自启动并退出旧托盘，再运行安装程序。"
    Abort
  checkEngine:
  SetRegView 32
  ReadRegStr $engine HKLM "${ENGINE}" "WeaselRoot"
  ReadRegStr $1 HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\Weasel" "UninstallString"
  ReadRegStr $2 HKLM "${ENGINE}" "InstallDir"
  SetRegView 64
  StrCmp $engine "" 0 present
  ReadRegStr $engine HKLM "${ENGINE}" "WeaselRoot"
  StrCmp $engine "" 0 present
  StrCmp $1 "" 0 other
  StrCmp $2 "" 0 other
  ReadRegStr $1 HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\Weasel" "UninstallString"
  StrCmp $1 "" 0 other
  ReadRegStr $1 HKCU "${ENGINE}" "RimeUserDir"
  StrCmp $1 "" 0 other
  IfFileExists "$APPDATA\Rime\*.*" other
  Return
  present:
    ${GetFileName} "$engine" $0
    StrCmp $0 "weasel-0.17.4" 0 other
    IfFileExists "$engine\WeaselServer.exe" 0 other
    IfFileExists "$engine\WeaselDeployer.exe" 0 other
    Return
  other:
    MessageBox MB_ICONSTOP "检测到其他版本、残留配置或不完整的 Rime 安装，已停止以保护原数据。此测试版支持 Weasel 0.17.4。"
    Abort
  conflict:
    MessageBox MB_ICONSTOP "已存在 Luna 测试版目录。请先从 Windows 已安装的应用中卸载旧测试版。"
    Abort
FunctionEnd

!macro clean
  Delete "$INSTDIR\profile\lua\luna_emoji.lua"
  RMDir "$INSTDIR\profile\lua"
  !include "payload-delete.nsh"
  RMDir "$INSTDIR\profile"
  RMDir "$INSTDIR\licenses"
  Delete "$INSTDIR\LunaTray.exe"
  Delete "$INSTDIR\Luna.exe"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
!macroend

Section
  SetRegView 64
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  File "out\LunaEngineSetup.exe"
  StrCmp $verifyOnly 1 0 normalEngine
  ClearErrors
  ExecWait '"$PLUGINSDIR\LunaEngineSetup.exe" /VERIFYONLY' $0
  IfErrors bad
  StrCmp $0 0 payload bad
  normalEngine:
  StrCmp $engine "" 0 payload
  DetailPrint "正在安装 Weasel 0.17.4…"
  ClearErrors
  ExecShellWait "runas" "$PLUGINSDIR\LunaEngineSetup.exe" "/install" SW_SHOWNORMAL $0
  IfErrors engineError
  StrCmp $0 0 payload
  engineError:
    MessageBox MB_ICONSTOP "系统组件安装未完成。请检查管理员权限后重试。"
    SetErrorLevel 3
    Abort
  payload:
  SetOutPath "$INSTDIR"
  File "out\Luna.exe"
  File "out\LunaTray.exe"
  SetOutPath "$INSTDIR\profile"
  File /r "profile\*.*"
  SetOutPath "$INSTDIR\licenses"
  File "licenses\*.*"
  SetOutPath "$INSTDIR"
  ClearErrors
  ExecWait '"$INSTDIR\Luna.exe" --test' $0
  IfErrors failed
  StrCmp $0 0 0 failed
  ExecWait '"$INSTDIR\LunaTray.exe" --test' $0
  IfErrors failed
  StrCmp $0 0 0 failed
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  IfErrors failed
  StrCmp $verifyOnly 1 verified
  DetailPrint "正在编译词库和拼音索引…"
  ExecWait '"$INSTDIR\Luna.exe" --install' $0
  IfErrors failed
  StrCmp $0 0 0 failed
  WriteRegStr HKCU "${KEY}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "1.0.0.3"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Luna.exe"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  IfFileExists "$SMPROGRAMS\Luna.lnk" end
  ClearErrors
  CreateShortCut "$SMPROGRAMS\Luna.lnk" "$INSTDIR\Luna.exe" "--system" "$INSTDIR\Luna.exe"
  IfErrors end
  WriteRegDWORD HKCU "${KEY}" "CreatedShortcut" 1
  Goto end
  failed:
    SetOutPath "$TEMP"
    StrCmp $verifyOnly 1 bad
    ReadRegStr $1 HKCU "Software\LunaIME\NativeBeta" "Owner"
    StrCmp $1 $INSTDIR retained
    !insertmacro clean
    Goto bad
  retained:
    MessageBox MB_ICONSTOP "未能完整恢复原配置。请运行 $INSTDIR\Uninstall.exe 重试。"
  bad:
    SetErrorLevel 4
    Abort
  verified:
    SetOutPath "$TEMP"
    !insertmacro clean
    IfFileExists "$INSTDIR\*.*" bad
    SetErrorLevel 0
  end:
SectionEnd

Function un.onInit
  StrCmp $INSTDIR "${HOME}" unValid
  SetErrorLevel 6
  Abort
  unValid:
FunctionEnd
Section "Uninstall"
  SetRegView 64
  ClearErrors
  ExecWait '"$INSTDIR\Luna.exe" --uninstall' $0
  IfErrors retryUn
  StrCmp $0 0 uninstallFiles
  retryUn:
    SetErrorLevel 5
    Abort
  uninstallFiles:
  ReadRegDWORD $0 HKCU "${KEY}" "CreatedShortcut"
  StrCmp $0 1 0 +2
  Delete "$SMPROGRAMS\Luna.lnk"
  DeleteRegKey HKCU "${KEY}"
  SetOutPath "$TEMP"
  !insertmacro clean
SectionEnd




