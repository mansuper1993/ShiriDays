param([string]$JavaHome = $env:JAVA_HOME)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath $fx)) { $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$out = Join-Path $root 'bin\android-dates'
[IO.Directory]::CreateDirectory($out) | Out-Null
& "$fx\csc.exe" /nologo /codepage:65001 /langversion:5 /optimize+ /r:System.Web.Extensions.dll "/out:$out\DateReference.exe" `
    "$root\src\Core.cs" "$root\src\SolarTerms.cs" "$PSScriptRoot\DateReference.cs"
if ($LASTEXITCODE) { throw 'C# reference compilation failed' }
& "$out\DateReference.exe" "$out\expected.tsv"
if ($LASTEXITCODE) { throw 'C# reference generation failed' }
& "$JavaHome\bin\javac.exe" --release 8 -Xlint:-options -encoding UTF-8 -d $out `
    "$root\android\src\cn\shiridays\app\Dates.java" "$root\android\src\cn\shiridays\app\TimeProgress.java" `
    "$PSScriptRoot\DatesTest.java"
if ($LASTEXITCODE) { throw 'Java compilation failed' }
& "$JavaHome\bin\java.exe" -cp $out cn.shiridays.app.DatesTest "$out\expected.tsv"
if ($LASTEXITCODE) { throw 'Date checks failed' }
