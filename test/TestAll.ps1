param([string]$Previous='')
$ErrorActionPreference='Stop'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if(!(Test-Path $fx)){ $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$opts=@('/nologo','/codepage:65001','/target:exe','/r:System.Xaml.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll','/r:System.IO.Compression.dll')
foreach($lib in 'WindowsBase','PresentationFramework','PresentationCore'){$opts+="/r:$fx\WPF\$lib.dll"}
function Confirm-ShiriCheck([string]$step) {
    if($LASTEXITCODE -ne 0){throw "Failed $step ($LASTEXITCODE)"}
}
Push-Location (Split-Path $PSScriptRoot)
try {
    $review=Join-Path $PSScriptRoot 'review'
    $ship=Join-Path $PSScriptRoot 'ship'
    $csc=Join-Path $fx 'csc.exe'
    & .\src\build.ps1 -Check -OutputDir $PSScriptRoot
    & .\test\Smoke.exe $review
    Confirm-ShiriCheck 'smoke tests'
    & $csc @opts /out:test\CoreTests.exe src\Core.cs test\CoreTests.cs
    Confirm-ShiriCheck 'core compile'
    & .\test\CoreTests.exe
    Confirm-ShiriCheck 'core tests'
    & .\test\EditorBuild.ps1
    Confirm-ShiriCheck 'editor tests'
    $assets=@('mark.png','coast.png','peaks.png','dusk.png','spring.png','love.png','birthday.png','exam.png','Editor.xaml','Styles.xaml') | ForEach-Object {"/resource:src\$_,$_"}
    & $csc @opts @assets /define:PROGRESS_ONLY /out:test\ProgressTest.exe src\Core.cs src\Ui.cs src\LunarPicker.cs src\Progress.cs test\ProgressTest.cs
    Confirm-ShiriCheck 'progress compile'
    & .\test\ProgressTest.exe
    Confirm-ShiriCheck 'progress tests'
    & $csc @opts @assets /out:test\MonthTest.exe src\Core.cs src\Ui.cs src\LunarPicker.cs src\Month.cs test\MonthTest.cs
    Confirm-ShiriCheck 'month compile'
    & .\test\MonthTest.exe
    Confirm-ShiriCheck 'month tests'
    & $csc @opts @assets /out:test\ShareTest.exe src\Core.cs src\Ui.cs src\LunarPicker.cs src\Looks.cs src\Notice.cs src\Share.cs test\ShareTest.cs
    Confirm-ShiriCheck 'card compile'
    Push-Location src
    try { & ..\test\ShareTest.exe; Confirm-ShiriCheck 'card tests' } finally {Pop-Location}
    $files=Get-ChildItem -Path .\src\*.cs | ForEach-Object {$_.FullName}
    if(Select-String -LiteralPath $files -Pattern '\bMessageBox\s*\.|\bMsgBox\s*\(' -Quiet){throw 'Native message dialog in application code'}
    & $csc @opts @assets /out:test\NoticeTest.exe /main:Shiri.NoticeTest @files test\NoticeTest.cs
    Confirm-ShiriCheck 'notice compile'
    & .\test\NoticeTest.exe
    Confirm-ShiriCheck 'notice behavior'
    & $csc @opts @assets /out:test\FlowTest.exe /main:Shiri.FlowTest @files test\FlowTest.cs
    Confirm-ShiriCheck 'flow compile'
    & .\test\FlowTest.exe
    Confirm-ShiriCheck 'recovery and delete flows'
    foreach($case in 'StartupTest','StartupUiTest','VisitPlanTest','VisitUiTest'){
        & $csc @opts @assets "/out:test\$case.exe" "/main:Shiri.$case" @files "test\$case.cs"
        Confirm-ShiriCheck "$case compile"
        & ".\test\$case.exe"
        Confirm-ShiriCheck $case
    }
    & $csc @opts @assets /out:test\DateToolTest.exe /main:Shiri.DateToolTest @files test\DateToolTest.cs
    Confirm-ShiriCheck 'calculator compile'
    & .\test\DateToolTest.exe
    Confirm-ShiriCheck 'calculator tests'
    & .\src\build.ps1 -OutputDir $ship
    $product=Join-Path $ship (([char]0x62fe).ToString()+[char]0x65e5+' 1.3.1.exe')
    & $csc @opts /out:test\ReleaseCheck.exe test\ReleaseCheck.cs
    Confirm-ShiriCheck 'integration compile'
    & .\test\ReleaseCheck.exe $product (Join-Path $review 'release-test.json')
    Confirm-ShiriCheck 'integration tests'
    if($Previous){
        & $csc @opts /out:test\Compat.exe test\Compat.cs
        Confirm-ShiriCheck 'compatibility compile'
        & .\test\Compat.exe $Previous $product $review
        Confirm-ShiriCheck 'compatibility tests'
    }
}finally{Pop-Location}
