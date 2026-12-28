# Cross-check the Windows serializers with Android on an explicitly selected emulator.
param(
    [Parameter(Mandatory)][ValidatePattern('^emulator-\d+$')][string]$Serial,
    [string]$Sdk = $env:ANDROID_HOME,
    [string]$Jdk = $env:JAVA_HOME,
    [string]$PlatformJar,
    [string]$BuildTools = '35.0.0'
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if (!$PlatformJar) { $PlatformJar = Join-Path $Sdk 'platforms\android-35\android.jar' }
$bt = Join-Path $Sdk "build-tools\$BuildTools"
$adb = Join-Path $Sdk 'platform-tools\adb.exe'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath $fx)) { $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$src = Join-Path $root 'android\src\cn\shiridays\app'
$out = Join-Path $root 'bin\android-backup'
$null = New-Item -ItemType Directory -Path "$out\classes" -Force
function Invoke-BackupTestTool($program) {
    & $program @args
    if ($LASTEXITCODE) { throw "$program failed ($LASTEXITCODE)" }
}

$opts = @('/nologo','/codepage:65001','/langversion:5','/optimize+','/main:BackupCompat',"/out:$out\Compat.exe")
foreach ($assembly in 'PresentationFramework','PresentationCore','WindowsBase') {
    $opts += "/reference:$fx\WPF\$assembly.dll"
}
$opts += @('/r:System.Xaml.dll','/r:System.Web.Extensions.dll','/r:System.Drawing.dll',
           '/r:System.Windows.Forms.dll','/r:System.IO.Compression.dll')
Invoke-BackupTestTool "$fx\csc.exe" @opts "$PSScriptRoot\BackupCompat.cs" "$root\src\*.cs"
Invoke-BackupTestTool "$out\Compat.exe" write $out "$root\src\mark.png"
$sources = @("$src\Day.java","$src\Dates.java","$src\Backup.java","$src\PhotoImport.java","$PSScriptRoot\BackupTest.java")
Invoke-BackupTestTool "$Jdk\bin\javac.exe" -encoding UTF-8 -source 8 -target 8 '-Xlint:-options' -bootclasspath "$PlatformJar;$bt\core-lambda-stubs.jar" -d "$out\classes" @sources
Invoke-BackupTestTool "$Jdk\bin\jar.exe" cf "$out\classes.jar" -C "$out\classes" .
Invoke-BackupTestTool "$Jdk\bin\java.exe" -cp "$bt\lib\d8.jar" com.android.tools.r8.D8 --min-api 26 --lib $PlatformJar --output "$out\test.jar" "$out\classes.jar"

$remote = '/data/local/tmp/shiridays-backup-' + [guid]::NewGuid().ToString('N')
Invoke-BackupTestTool $adb -s $Serial shell mkdir $remote
try {
    Invoke-BackupTestTool $adb -s $Serial push "$out\test.jar" "$out\windows.shiri" "$out\windows.json" "$remote/"
    Invoke-BackupTestTool $adb -s $Serial shell chmod 444 "$remote/test.jar"
    Invoke-BackupTestTool $adb -s $Serial shell "CLASSPATH=$remote/test.jar app_process / cn.shiridays.app.BackupTest $remote"
    Invoke-BackupTestTool $adb -s $Serial pull "$remote/android.shiri" "$remote/android.json" $out
    Invoke-BackupTestTool "$out\Compat.exe" read $out
} finally {
    if ($remote -match '^/data/local/tmp/shiridays-backup-[0-9a-f]{32}$') {
        Invoke-BackupTestTool $adb -s $Serial shell rm -r $remote
    }
}
