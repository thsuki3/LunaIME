Unicode true
!include "LogicLib.nsh"
!include "FileFunc.nsh"
Name "Luna - Weasel 0.17.4"
Icon "src\moon.ico"
OutFile "out\LunaEngineSetup.exe"
RequestExecutionLevel user
SilentInstall silent
SetCompress off
CRCCheck force
Var menu
Var backup

; Move only a newly created, dedicated Weasel group. Never merge folders.
Function ArchiveGroup
  IfFileExists "$backup" done
  IfFileExists "$backup\*.*" done
  IfFileExists "$menu\小狼毫输入法\小狼毫算法服务.lnk" chinese
  IfFileExists "$menu\小狼毫輸入法\小狼毫算法服務.lnk" traditional
  IfFileExists "$menu\Weasel\Weasel Server.lnk" english done
  chinese:
    Rename "$menu\小狼毫输入法" "$backup"
    Goto done
  traditional:
    Rename "$menu\小狼毫輸入法" "$backup"
    Goto done
  english:
    Rename "$menu\Weasel" "$backup"
  done:
FunctionEnd

Section
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  ${GetParameters} $0
  StrCmp $0 "/VERIFYONLY" simulate
  StrCmp $0 "/install" 0 stop
  SetShellVarContext all
  StrCpy $menu "$SMPROGRAMS"
  StrCpy $backup "$APPDATA\Luna-Weasel-0.17.4-Shortcuts"
  StrCpy $1 0
  IfFileExists "$menu\小狼毫输入法\*.*" existing
  IfFileExists "$menu\小狼毫輸入法\*.*" existing
  IfFileExists "$menu\Weasel\*.*" existing
  StrCpy $1 1
  existing:
  SetRegView 32
  ReadRegStr $2 HKLM "Software\Rime\Weasel" "WeaselRoot"
  StrCmp $2 "" 0 stop
  SetRegView 64
  ReadRegStr $2 HKLM "Software\Rime\Weasel" "WeaselRoot"
  StrCmp $2 "" 0 stop
  File "tools\WeaselSetupOfficial.exe"
  ClearErrors
  ExecWait '"$PLUGINSDIR\WeaselSetupOfficial.exe" /S' $2
  IfErrors stop
  StrCmp $2 0 0 stop
  StrCmp $1 1 0 ok
  Call ArchiveGroup
  Goto ok
  simulate:
  StrCpy $menu "$PLUGINSDIR\Programs"
  StrCpy $backup "$PLUGINSDIR\Backup"
  CreateDirectory "$menu\小狼毫输入法"
  CreateShortCut "$menu\小狼毫输入法\小狼毫算法服务.lnk" "$EXEPATH"
  Call ArchiveGroup
  IfFileExists "$menu\小狼毫输入法\*.*" stop
  IfFileExists "$backup\小狼毫算法服务.lnk" 0 stop
  CreateDirectory "$menu\Weasel"
  CreateShortCut "$menu\Weasel\Weasel Server.lnk" "$EXEPATH"
  Call ArchiveGroup
  IfFileExists "$menu\Weasel\Weasel Server.lnk" ok
  stop:
    SetErrorLevel 1
    Quit
  ok:
    SetErrorLevel 0
SectionEnd
