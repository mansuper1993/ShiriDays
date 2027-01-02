# Run after building the app. Only this copy of the installer redirects HKCU to
# a temporary INI and puts all shortcuts beside it. The app itself never runs.
[CmdletBinding()]
param(
    [string] $AppExe = (Join-Path $PSScriptRoot '..\bin\拾日 1.5.1.exe'),
    [string] $MakeNSIS = 'makensis.exe'
)
$ErrorActionPreference = 'Stop'
$app = Get-Item -LiteralPath $AppExe
$compiler = (Get-Command -Name $MakeNSIS -CommandType Application | Select-Object -First 1).Source
$temp = (Get-Item -LiteralPath ([IO.Path]::GetTempPath())).FullName.TrimEnd('\')
$root = (New-Item -ItemType Directory -Path (Join-Path $temp ('ShiriTest-' + [guid]::NewGuid().ToString('N')))).FullName
$setup = "$root\ShiriTest.exe"
$first = "$root\first"
$custom = "$root\自定义 目录\拾日"
$aliasPath = "$root\junction"
$foreign = "$root\another"

function Assert-Installer([bool] $ok, [string] $message) {
    if (!$ok) { throw $message }
}
function Invoke-Installer([string] $file, [string] $options, [int] $expected = 0) {
    $process = Start-Process -FilePath $file -ArgumentList $options -PassThru -WindowStyle Hidden
    if (!$process.WaitForExit(30000)) { throw "Timeout running $file $options" }
    Assert-Installer ($process.ExitCode -eq $expected) "$file $options returned $($process.ExitCode), expected $expected"
}

try {
    foreach ($name in 'menu','startup','desktop','another') {
        New-Item -ItemType Directory -Path "$root\$name" | Out-Null
    }
    Set-Content -LiteralPath "$root\state.ini" -Value '' -Encoding Unicode
    $source = Get-Content -LiteralPath "$PSScriptRoot\ShiriDays.nsi" -Raw -Encoding UTF8
    $source = $source.Replace('..\src\app.ico', '${TESTROOT}\app.ico').Replace('$LOCALAPPDATA\Programs\ShiriDays\${VER}', '${TESTROOT}\first')
    $source = $source.Replace('$SMPROGRAMS', '${TESTROOT}\menu').Replace('$SMSTARTUP', '${TESTROOT}\startup').Replace('$DESKTOP', '${TESTROOT}\desktop')
    $source = $source.Replace('ShiriDays_CAE155E4_Book', 'ShiriDays_Test_' + [guid]::NewGuid().ToString('N'))
    $source = $source -replace '(?m)^InstallDirRegKey HKCU .*$', ''
    $source = $source -replace 'ReadRegStr (\$\w+) HKCU', 'ReadINIStr $1 "$${TESTROOT}\state.ini"'
    $source = $source -replace 'WriteReg(Str|DWORD) HKCU', 'WriteINIStr "$${TESTROOT}\state.ini"'
    $source = $source -replace 'DeleteRegKey HKCU', 'DeleteINISec "$${TESTROOT}\state.ini"'
    if ($source -match 'WriteReg|DeleteReg|HKCU|\$SMPROGRAMS|\$SMSTARTUP|\$DESKTOP|\$LOCALAPPDATA') {
        throw 'Installer isolation failed. Check new registry keys or paths before testing.'
    }
    Copy-Item -LiteralPath "$PSScriptRoot\..\src\app.ico" -Destination $root
    [IO.File]::WriteAllText("$root\test.nsi", $source, [Text.Encoding]::UTF8)
    & $compiler /V2 /WX "/DAPP_EXE=$($app.FullName)" "/DTESTROOT=$root" "/DSETUP_EXE=$setup" /DINSTALLED_KB=18000 "$root\test.nsi"
    if ($LASTEXITCODE) { throw 'Test installer build failed' }

    Set-Content -LiteralPath "$root\menu\拾日.lnk" -Value "existing"
    Invoke-Installer $setup '/S'
    Assert-Installer ((Test-Path "$first\ShiriDays.exe") -and !(Test-Path "$root\startup\拾日 1.5.1.lnk")) 'Fresh installation failed'
    $shell = New-Object -ComObject WScript.Shell
    $startup = $shell.CreateShortcut("$root\startup\拾日 1.5.1.lnk")
    $startup.Description = '拾日 · 登录 Windows 时启动'
    $startup.Arguments = '--startup'
    $startup.TargetPath = "$first\ShiriDays.exe"
    $startup.WorkingDirectory = $first
    $startup.Save()
    Copy-Item -LiteralPath "$root\menu\拾日 1.5.1.lnk" -Destination "$root\desktop\拾日 1.5.1.lnk"
    Set-Content -LiteralPath "$first\keep.txt" -Value 'untouched'
    Invoke-Installer $setup "/S /D=$custom"
    Assert-Installer ((Test-Path "$first\keep.txt") -and !(Test-Path "$first\*.exe")) 'Old folder cleanup failed'
    foreach ($name in 'startup','menu','desktop') {
        $link = $shell.CreateShortcut("$root\$name\拾日 1.5.1.lnk")
        $arguments = if ($name -eq 'startup') { '--startup' } else { '' }
        Assert-Installer ($link.TargetPath -eq "$custom\ShiriDays.exe" -and $link.WorkingDirectory -eq $custom -and
            $link.Arguments -eq $arguments) "Failed to update $name shortcut"
    }

    Invoke-Installer $setup "/S /D=$custom"
    New-Item -ItemType Junction -Path $aliasPath -Target $custom | Out-Null
    try { Invoke-Installer $setup "/S /D=$aliasPath" }
    finally { [IO.Directory]::Delete($aliasPath) }
    Assert-Installer ((Test-Path "$custom\ShiriDays.exe") -and (Get-Content "$root\state.ini") -contains "InstallLocation=$custom") 'Alias broke installation'
    Set-Content -LiteralPath "$foreign\Uninstall.exe" -Value 'unrelated'
    Invoke-Installer $setup "/S /D=$foreign" 2
    Assert-Installer ((Get-Content "$foreign\Uninstall.exe") -eq 'unrelated') 'Overwrote another uninstaller'
    Copy-Item -LiteralPath "$custom\Uninstall.exe" -Destination "$foreign\Uninstall.exe" -Force
    Invoke-Installer "$foreign\Uninstall.exe" "/S _?=$foreign" 12

    $desktop = $shell.CreateShortcut("$root\desktop\拾日 1.5.1.lnk")
    $desktop.Description = 'Unrelated shortcut'
    $desktop.Save()
    Set-Content -LiteralPath "$custom\keep.txt" -Value 'untouched'
    Invoke-Installer "$custom\Uninstall.exe" '/S'
    for ($n = 0; $n -lt 100 -and (Test-Path "$custom\Uninstall.exe"); $n++) { Start-Sleep -Milliseconds 100 }
    Assert-Installer ((Test-Path "$custom\keep.txt") -and !(Test-Path "$custom\*.exe")) 'Uninstall cleanup failed'
    Assert-Installer ((Test-Path "$root\desktop\拾日 1.5.1.lnk") -and !(Test-Path "$root\startup\拾日 1.5.1.lnk") -and
        !(Test-Path "$root\menu\拾日 1.5.1.lnk")) 'Uninstall shortcut ownership failed'
    Assert-Installer ((Get-Content "$root\menu\拾日.lnk") -eq 'existing') 'Touched another version shortcut'
    'Isolated installer checks passed.'
} finally {
    if ([IO.Path]::GetDirectoryName($root) -eq $temp -and [IO.Path]::GetFileName($root) -match '^ShiriTest-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $root -Recurse -Force
    }
}
