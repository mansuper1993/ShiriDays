Unicode true
ManifestDPIAware true
RequestExecutionLevel user
SetCompressor /SOLID lzma
SetCompressorDictSize 32
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
!include "Win\COM.nsh"
!define VER "1.5.1"
!define BIN "ShiriDays.exe"
!define SITE "https://github.com/mansuper1993/ShiriDays"
!ifndef APP_EXE
  !error "Build with installer\package.ps1 to specify a verified ${VER} EXE."
!endif
!ifndef SETUP_EXE
  !error "Missing SETUP_EXE output path."
!endif
!define APPMUTEX "Local\ShiriDays_CAE155E4_Book_${VER}"
!define BASE "$LOCALAPPDATA\Programs\ShiriDays\${VER}"
!define MENU "$SMPROGRAMS"
!define START "$SMSTARTUP"
!define DESK "$DESKTOP"
!define REGKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ShiriDays-${VER}"
!define LINKDESC "拾日 · 桌面倒数日与纪念日"
Var PreviousDir
OutFile "${SETUP_EXE}"
Name "拾日"
Caption "拾日 ${VER} 安装"
UninstallCaption "卸载拾日 ${VER}"
InstallDir "${BASE}"
InstallDirRegKey HKCU "${REGKEY}" "InstallLocation"
VIProductVersion "${VER}.0"
VIAddVersionKey /LANG=2052 "ProductName" "拾日"
VIAddVersionKey /LANG=2052 "CompanyName" "ShiriDays"
VIAddVersionKey /LANG=2052 "FileDescription" "拾日 ${VER} 安装程序"
VIAddVersionKey /LANG=2052 "FileVersion" "${VER}.0"
VIAddVersionKey /LANG=2052 "ProductVersion" "${VER}"
VIAddVersionKey /LANG=2052 "LegalCopyright" "ShiriDays"
BrandingText "拾日 · ShiriDays"
!define MUI_ICON "..\src\app.ico"
!define MUI_UNICON "..\src\app.ico"
!define MUI_WELCOMEPAGE_TITLE "安装拾日 ${VER}"
!define MUI_WELCOMEPAGE_TEXT "拾日将为当前用户安装，并添加开始菜单快捷方式。下一步可以选择安装位置。$\r$\n$\r$\n拾日 ${VER} 独立保存日子、照片和设置，首次打开会创建示例日子。$\r$\n$\r$\n全新安装首次运行时默认开机自启，可在「偏好设置 → 启动」中关闭。"
!insertmacro MUI_PAGE_WELCOME
!define MUI_DIRECTORYPAGE_TEXT_TOP "请选择当前用户可写入的文件夹。更换位置时，拾日会更新已有的快捷方式。本版本的数据目录不随安装位置改变。"
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE CheckDestination
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "拾日已安装"
!define MUI_FINISHPAGE_TEXT "以后可以从开始菜单打开拾日。$\r$\n$\r$\n若要彻底退出，请右键单击系统托盘中的拾日图标，选择「退出拾日」。"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${BIN}"
!define MUI_FINISHPAGE_RUN_TEXT "打开拾日"
!define MUI_FINISHPAGE_SHOWREADME "${SITE}"
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION DesktopLink
!define MUI_FINISHPAGE_SHOWREADME_TEXT "创建桌面快捷方式"
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!insertmacro MUI_PAGE_FINISH
!define MUI_UNCONFIRMPAGE_TEXT_TOP "将移除拾日及其快捷方式。日子、照片、见面计划和偏好设置会保留在本机。"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "SimpChinese"

!macro CheckRunning
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "${APPMUTEX}") p.r0'
  ${If} $0 P<> 0
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_OK|MB_ICONINFORMATION "拾日 ${VER} 正在运行。请右键单击系统托盘中的拾日图标，选择「退出拾日」，然后重试。" /SD IDOK
    SetErrorLevel 10
    Abort
  ${EndIf}
!macroend

; Only replace/remove the two program files recorded for this installation.
; Leave unrelated files, including another product's Uninstall.exe, untouched.
!macro ReadInstallation
  ReadRegStr $PreviousDir HKCU "${REGKEY}" "InstallLocation"
  ReadRegStr $0 HKCU "${REGKEY}" "DisplayIcon"
  ReadRegStr $1 HKCU "${REGKEY}" "DisplayVersion"
  ${If} $PreviousDir == ""
  ${OrIf} $0 != "$PreviousDir\${BIN}"
  ${OrIf} $1 != "${VER}"
    StrCpy $PreviousDir ""
  ${Else}
    ${IfNot} ${FileExists} "$PreviousDir\${BIN}"
    ${AndIfNot} ${FileExists} "$PreviousDir\Uninstall.exe"
      StrCpy $PreviousDir ""
    ${ElseIf} ${FileExists} "$PreviousDir\${BIN}"
      ${GetFileVersion} "$PreviousDir\${BIN}" $2
      ${If} $2 != "$1.0"
        StrCpy $PreviousDir ""
      ${EndIf}
    ${EndIf}
    ${If} $PreviousDir != ""
    ${AndIf} ${FileExists} "$PreviousDir\Uninstall.exe"
      ${GetFileVersion} "$PreviousDir\Uninstall.exe" $2
      ${If} $2 != "$1.0"
        StrCpy $PreviousDir ""
      ${EndIf}
    ${EndIf}
  ${EndIf}
!macroend

Function .onInit
  SetShellVarContext current
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_OK|MB_ICONEXCLAMATION "运行拾日需要 Microsoft .NET Framework 4.8 或更高版本。请先安装该组件。" /SD IDOK
    SetErrorLevel 11
    Abort
  ${EndIf}
  !insertmacro CheckRunning
FunctionEnd

Function un.onInit
  SetShellVarContext current
  !insertmacro ReadInstallation
  ${If} $INSTDIR != $PreviousDir
    MessageBox MB_OK|MB_ICONEXCLAMATION "此文件夹与拾日的安装记录不符。请从 Windows 的「已安装的应用」中卸载拾日。" /SD IDOK
    SetErrorLevel 12
    Abort
  ${EndIf}
  !insertmacro CheckRunning
FunctionEnd

; Resolve junctions and 8.3 aliases. Use the existing registration if both
; names refer to the same directory, so a reinstall never deletes its own files.
Function ResolveDirectory
  System::Call 'kernel32::CreateFileW(w r0, i 0, i 7, p 0, i 3, i 0x02000000, p 0) p.r1'
  StrCpy $0 ""
  ${If} $1 P<> -1
    System::Call 'kernel32::GetFinalPathNameByHandleW(p r1, w .r0, i ${NSIS_MAX_STRLEN}, i 2) i.r2'
    System::Call 'kernel32::CloseHandle(p r1)'
    ${If} $2 = 0
    ${OrIf} $2 >= ${NSIS_MAX_STRLEN}
      StrCpy $0 ""
    ${EndIf}
  ${EndIf}
FunctionEnd

Function CheckDestination
  !insertmacro ReadInstallation
  ${If} $PreviousDir != ""
  ${AndIf} $INSTDIR != $PreviousDir
    StrCpy $0 $PreviousDir
    Call ResolveDirectory
    StrCpy $3 $0
    StrCpy $0 $INSTDIR
    Call ResolveDirectory
    ${If} $0 != ""
    ${AndIf} $0 == $3
      StrCpy $INSTDIR $PreviousDir
    ${EndIf}
  ${EndIf}
  ${If} $INSTDIR != $PreviousDir
    ${If} ${FileExists} "$INSTDIR\${BIN}"
    ${OrIf} ${FileExists} "$INSTDIR\Uninstall.exe"
      MessageBox MB_OK|MB_ICONEXCLAMATION "文件夹内已有同名程序或卸载文件。请选择其他文件夹，或新建一个空文件夹。" /SD IDOK
      Abort
    ${EndIf}
  ${EndIf}
FunctionEnd

Function DesktopLink
  SetOutPath "$INSTDIR"
  IfFileExists "${DESK}\拾日 ${VER}.lnk" +2
  CreateShortcut "${DESK}\拾日 ${VER}.lnk" "$INSTDIR\${BIN}" "" "$INSTDIR\${BIN}" 0 SW_SHOWNORMAL "" "${LINKDESC}"
FunctionEnd

Section "拾日"
  ; Silent /D= installs skip the directory page. Recheck before writing.
  Call CheckDestination
  ClearErrors
  SetOutPath "$INSTDIR"
  IfErrors installFailed
  SetOverwrite on
  File "/oname=${BIN}" "${APP_EXE}"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  IfErrors installFailed
  WriteRegStr HKCU "${REGKEY}" "DisplayName" "拾日 ${VER}"
  WriteRegStr HKCU "${REGKEY}" "DisplayVersion" "${VER}"
  WriteRegStr HKCU "${REGKEY}" "Publisher" "ShiriDays"
  WriteRegStr HKCU "${REGKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${REGKEY}" "DisplayIcon" "$INSTDIR\${BIN}"
  WriteRegStr HKCU "${REGKEY}" "URLInfoAbout" "${SITE}"
  WriteRegStr HKCU "${REGKEY}" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegStr HKCU "${REGKEY}" "QuietUninstallString" '$\"$INSTDIR\Uninstall.exe$\" /S'
  WriteRegDWORD HKCU "${REGKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${REGKEY}" "NoRepair" 1
  WriteRegDWORD HKCU "${REGKEY}" "EstimatedSize" ${INSTALLED_KB}
  IfErrors installFailed
  ${If} $PreviousDir != ""
  ${AndIf} $PreviousDir != $INSTDIR
    Call UpdateOwnedLinks
    Delete "$PreviousDir\${BIN}"
    Delete "$PreviousDir\Uninstall.exe"
    RMDir "$PreviousDir"
  ${EndIf}
  IfFileExists "${MENU}\拾日 ${VER}.lnk" +2
  CreateShortcut "${MENU}\拾日 ${VER}.lnk" "$INSTDIR\${BIN}" "" "$INSTDIR\${BIN}" 0 SW_SHOWNORMAL "" "${LINKDESC}"
  Goto done
  installFailed:
    MessageBox MB_OK|MB_ICONEXCLAMATION "安装未完成。请确认当前用户有权写入所选文件夹，并检查可用空间。" /SD IDOK
    Abort
  done:
SectionEnd

; Retarget links on moves, remove them on uninstall. Never create an absent
; startup or desktop link, or replace an unrelated shortcut of the same name.
!macro OwnedLinks PREFIX
Function ${PREFIX}UpdateOwnedLink
  IfFileExists "$R0" 0 done
  !insertmacro ComHlpr_CreateInProcInstance ${CLSID_ShellLink} ${IID_IShellLink} r0 ""
  ${If} $0 P<> 0
    ${IUnknown::QueryInterface} $0 '("${IID_IPersistFile}",.r1)'
    ${If} $1 P<> 0
      ${IPersistFile::Load} $1 '("$R0",0).r2'
      ${If} $2 = 0
        ${IShellLink::GetPath} $0 '(.r3,${NSIS_MAX_STRLEN},0,4).r2'
        ${IShellLink::GetDescription} $0 '(.r4,${NSIS_MAX_STRLEN}).r5'
        ${IShellLink::GetArguments} $0 '(.r6,${NSIS_MAX_STRLEN}).r7'
        ${If} $2 = 0
        ${AndIf} $5 = 0
        ${AndIf} $7 = 0
        ${AndIf} $3 == "$PreviousDir\${BIN}"
        ${AndIf} $4 == $R1
        ${AndIf} $6 == $R2
          !if "${PREFIX}" == "un."
            Delete "$R0"
          !else
            CreateShortcut "$R0" "$INSTDIR\${BIN}" "$R2" "$INSTDIR\${BIN}" 0 SW_SHOWNORMAL "" "$R1"
          !endif
        ${EndIf}
      ${EndIf}
      ${IUnknown::Release} $1 ""
    ${EndIf}
    ${IUnknown::Release} $0 ""
  ${EndIf}
  done:
FunctionEnd

Function ${PREFIX}UpdateOwnedLinks
  StrCpy $R0 "${START}\拾日 ${VER}.lnk"
  StrCpy $R1 "拾日 · 登录 Windows 时启动"
  StrCpy $R2 "--startup"
  Call ${PREFIX}UpdateOwnedLink
  StrCpy $R0 "${MENU}\拾日 ${VER}.lnk"
  StrCpy $R1 "${LINKDESC}"
  StrCpy $R2 ""
  Call ${PREFIX}UpdateOwnedLink
  StrCpy $R0 "${DESK}\拾日 ${VER}.lnk"
  Call ${PREFIX}UpdateOwnedLink
FunctionEnd
!macroend
!insertmacro OwnedLinks ""
!insertmacro OwnedLinks "un."

Section "Uninstall"
  Call un.UpdateOwnedLinks
  Delete "$INSTDIR\${BIN}"
  Delete "$INSTDIR\Uninstall.exe"
  DeleteRegKey HKCU "${REGKEY}"
  RMDir "$INSTDIR"
SectionEnd
