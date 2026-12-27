Unicode true
ManifestDPIAware true
RequestExecutionLevel user
SetCompressor /SOLID lzma
SetCompressorDictSize 32
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "Win\COM.nsh"
!define VER "1.3.1"
!define BIN "ShiriDays.exe"
!define SITE "https://github.com/mansuper1993/ShiriDays"
!ifndef APP_EXE
  !error "Build with installer\package.ps1 to specify a verified 1.3.1 EXE."
!endif
!ifndef SETUP_EXE
  !error "Missing SETUP_EXE output path."
!endif
!define APPMUTEX "Local\ShiriDays_CAE155E4_Book"
!define BASE "$LOCALAPPDATA\Programs\ShiriDays"
!define MENU "$SMPROGRAMS"
!define START "$SMSTARTUP"
!define DESK "$DESKTOP"
!define REGKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ShiriDays"
OutFile "${SETUP_EXE}"
Name "拾日"
Caption "拾日 ${VER} 安装"
UninstallCaption "卸载拾日 ${VER}"
InstallDir "${BASE}"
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
!define MUI_WELCOMEPAGE_TEXT "月历和日期选择器现在同时显示公历与农历。初一标出农历月份，闰月也能一眼认出。$\r$\n$\r$\n拾日将安装到当前用户的程序目录，并添加开始菜单快捷方式。升级会保留已有的日子和设置。$\r$\n$\r$\n全新安装首次运行时默认开机自启。可在「偏好设置 → 启动」中关闭。$\r$\n$\r$\n点击「安装」继续。"
!define MUI_WELCOMEPAGE_BUTTON "$(^InstallBtn)"
!insertmacro MUI_PAGE_WELCOME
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
    MessageBox MB_OK|MB_ICONINFORMATION "拾日正在运行。请右键单击系统托盘中的拾日图标，选择「退出拾日」，然后重试。" /SD IDOK
    SetErrorLevel 10
    Abort
  ${EndIf}
!macroend
Function .onInit
  SetShellVarContext current
  StrCpy $INSTDIR "${BASE}"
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
  ${If} $INSTDIR != "${BASE}"
    SetErrorLevel 12
    Abort
  ${EndIf}
  !insertmacro CheckRunning
FunctionEnd

Function DesktopLink
  SetOutPath "$INSTDIR"
  IfFileExists "${DESK}\拾日.lnk" +2
  CreateShortcut "${DESK}\拾日.lnk" "$INSTDIR\${BIN}" "" "$INSTDIR\${BIN}" 0 SW_SHOWNORMAL "" "拾日 · 桌面倒数日与纪念日"
FunctionEnd

Section "拾日"
  SetOutPath "$INSTDIR"
  SetOverwrite on
  File "/oname=${BIN}" "${APP_EXE}"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  IfFileExists "${MENU}\拾日.lnk" +2
  CreateShortcut "${MENU}\拾日.lnk" "$INSTDIR\${BIN}" "" "$INSTDIR\${BIN}" 0 SW_SHOWNORMAL "" "拾日 · 桌面倒数日与纪念日"
  WriteRegStr HKCU "${REGKEY}" "DisplayName" "拾日"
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
SectionEnd

; Remove only shortcuts that point to this installation and carry our description.
Function un.RemoveOwnedLink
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
        ${AndIf} $3 == "$INSTDIR\${BIN}"
        ${AndIf} $4 == $R1
        ${AndIf} $6 == $R2
          Delete "$R0"
        ${EndIf}
      ${EndIf}
      ${IUnknown::Release} $1 ""
    ${EndIf}
    ${IUnknown::Release} $0 ""
  ${EndIf}
  done:
FunctionEnd

Section "Uninstall"
  StrCpy $R0 "${START}\拾日.lnk"
  StrCpy $R1 "拾日 · 登录 Windows 时启动"
  StrCpy $R2 "--startup"
  Call un.RemoveOwnedLink
  StrCpy $R0 "${MENU}\拾日.lnk"
  StrCpy $R1 "拾日 · 桌面倒数日与纪念日"
  StrCpy $R2 ""
  Call un.RemoveOwnedLink
  StrCpy $R0 "${DESK}\拾日.lnk"
  Call un.RemoveOwnedLink
  Delete "$INSTDIR\${BIN}"
  Delete "$INSTDIR\Uninstall.exe"
  DeleteRegKey HKCU "${REGKEY}"
  RMDir "$INSTDIR"
SectionEnd