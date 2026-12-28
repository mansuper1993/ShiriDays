# Install or update on a dedicated emulator. This does not clear any existing records.
param(
    [Parameter(Mandatory)][ValidatePattern('^emulator-\d+$')][string]$Serial,
    [string]$Sdk = $env:ANDROID_HOME
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$adb = Join-Path $Sdk 'platform-tools\adb.exe'
$apk = Join-Path $root 'bin\ShiriDays-1.5.0-Android.apk'
$package = 'cn.shiridays.app'
function Invoke-ShiriAdb {
    $result = & $adb -s $Serial @args
    if ($LASTEXITCODE) { throw "adb $args failed" }
    return $result
}
if ((Invoke-ShiriAdb shell getprop ro.kernel.qemu) -ne '1') { throw 'Use a test emulator.' }
Invoke-ShiriAdb install -r $apk
Invoke-ShiriAdb shell am force-stop $package
Invoke-ShiriAdb shell am start -W -n "$package/.MainActivity"
$remote = '/data/local/tmp/shiri-ui-' + [guid]::NewGuid().ToString('N') + '.xml'
$file = Join-Path "$root\bin" "$Serial-ui.xml"
function Read-ShiriScreen([string]$expected) {
    $null = Invoke-ShiriAdb shell uiautomator dump $remote
    $null = Invoke-ShiriAdb pull $remote $file
    [xml]$xml = Get-Content -Raw -Encoding UTF8 -LiteralPath $file
    $screen = $xml.SelectNodes("//node[@package='$package' and @text!='']")
    if ($screen.text -notcontains $expected) { throw "Expected $expected. Saw $($screen.text)" }
    return $screen
}
function Tap-ShiriLabel($screen, [string]$label) {
    $target = $screen | Where-Object { $_.text -eq $label } | Select-Object -Last 1
    if ($target.bounds -notmatch '^\[(\d+),(\d+)\]\[(\d+),(\d+)\]$') { throw "Missing $label" }
    $x = [int](([int]$Matches[1] + [int]$Matches[3])/2)
    $y = [int](([int]$Matches[2] + [int]$Matches[4])/2)
    $null = Invoke-ShiriAdb shell input tap $x $y
    Start-Sleep -Milliseconds 350
}
try {
    $page = Read-ShiriScreen '全部日子'
    Tap-ShiriLabel $page '月历'
    $page = Read-ShiriScreen '回到今天'
    Tap-ShiriLabel $page '相逢有期'
    $page = Read-ShiriScreen '添加人物'
    Tap-ShiriLabel $page '更多'
    $page = Read-ShiriScreen '偏好设置'
    Tap-ShiriLabel $page '时光进度'
    $null = Read-ShiriScreen '这一年的每一天'
    $null = Invoke-ShiriAdb shell input keyevent BACK
    $page = Read-ShiriScreen '日期计算'
    Tap-ShiriLabel $page '日期计算'
    $null = Read-ShiriScreen '日期推算'
    $null = Invoke-ShiriAdb shell input keyevent BACK
    $page = Read-ShiriScreen '偏好设置'
    Tap-ShiriLabel $page '日子'
    $null = Read-ShiriScreen '全部日子'
    'PASS install, cold start, list, month, visits, settings, progress, calculator, back and home'
} finally {
    $null = Invoke-ShiriAdb shell rm -f $remote
}
