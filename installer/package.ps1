# Run from the project root on Windows with NSIS 3 on PATH.
# .\installer\package.ps1 -OutputDir .\bin
# .\installer\package.ps1 -AppExe '.\bin\拾日 1.5.1.exe' -MakeNSIS 'C:\NSIS\Bin\makensis.exe' -OutputDir .\dist
[CmdletBinding()]
param(
    [string] $OutputDir = (Join-Path $PSScriptRoot '..\bin'),
    [Alias('ExePath')] [string] $AppExe,
    [string] $MakeNSIS = 'makensis.exe'
)
$ErrorActionPreference = 'Stop'
$version = '1.5.1'
$compiler = Get-Command -Name $MakeNSIS -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if (!$compiler) { throw '找不到 makensis.exe。请将 NSIS 3 加入 PATH，或用 -MakeNSIS 指定编译器路径。' }
$dest = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDir)
if (!$AppExe) {
    & (Join-Path $PSScriptRoot '..\src\build.ps1') -OutputDir $dest | Out-Host
    $AppExe = Join-Path $dest "拾日 $version.exe"
}
$app = Get-Item -LiteralPath $AppExe
if ($app.Extension -ne '.exe' -or $app.VersionInfo.FileVersion -ne "$version.0" -or
    $app.VersionInfo.ProductName -ne '拾日 · 倒数日与纪念日') {
    throw "请选择拾日 $version 主程序 EXE。"
}
[void][IO.Directory]::CreateDirectory($dest)
$setup = Join-Path $dest "ShiriDays-$version-Setup.exe"
if ($setup -eq $app.FullName) { throw '安装包输出路径不能与输入的主程序相同。' }

# Build beside the final installer. A compiler failure must not replace a working installer.
$temp = Join-Path $dest ('ShiriDays-' + [Guid]::NewGuid().ToString('N') + '.tmp.exe')
try {
    $kb = [math]::Ceiling($app.Length / 1KB) + 128
    $options = @('/V2', '/WX', "/DAPP_EXE=$($app.FullName)", "/DSETUP_EXE=$temp", "/DINSTALLED_KB=$kb")
    & $compiler.Source @options (Join-Path $PSScriptRoot 'ShiriDays.nsi') | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "NSIS 打包失败，退出码为 $LASTEXITCODE。" }
    if ([Diagnostics.FileVersionInfo]::GetVersionInfo($temp).FileVersion -ne "$version.0") {
        throw '安装包版本与主程序不匹配。'
    }
    if ([IO.File]::Exists($setup)) { [IO.File]::Replace($temp, $setup, [System.Management.Automation.Language.NullString]::Value) }
    else { [IO.File]::Move($temp, $setup) }
    Get-Item -LiteralPath $setup | Select-Object FullName, Length
} finally {
    if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) }
}
