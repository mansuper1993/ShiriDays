param([string]$JavaHome = $env:JAVA_HOME)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$out = Join-Path $root 'bin\android-visits'
[IO.Directory]::CreateDirectory($out) | Out-Null
& "$JavaHome\bin\javac.exe" --release 8 -Xlint:-options -encoding UTF-8 -d $out `
    "$root\android\src\cn\shiridays\app\VisitPlan.java" "$PSScriptRoot\VisitPlanTest.java"
if ($LASTEXITCODE) { throw 'Visit plan compilation failed' }
& "$JavaHome\bin\java.exe" -cp $out cn.shiridays.app.VisitPlanTest
if ($LASTEXITCODE) { throw 'Visit plan checks failed' }
