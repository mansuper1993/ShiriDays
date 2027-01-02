param([string]$OutputDir=$PSScriptRoot,[switch]$Check)
$ErrorActionPreference='Stop'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath $fx)) { $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$output=[IO.Path]::GetFullPath($OutputDir)
[IO.Directory]::CreateDirectory($output) | Out-Null
Push-Location -LiteralPath $PSScriptRoot
try {
    $opts=@('/nologo','/codepage:65001','/langversion:5','/optimize+','/platform:anycpu','/win32manifest:app.manifest','/win32icon:app.ico')
    foreach ($assembly in @('PresentationFramework','PresentationCore','WindowsBase')) {
      $opts+="/reference:$fx\WPF\$assembly.dll"
    }
    $opts+=@('/reference:System.Xaml.dll','/reference:System.Web.Extensions.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll')
    $opts+=@('/reference:System.IO.Compression.dll')
    foreach ($file in @('coast.png','spring.png','dusk.png','peaks.png','mark.png','love.png','birthday.png','exam.png','Editor.xaml','Styles.xaml')) {
      $opts+="/resource:$file,$file"
    }
    $src=@('Core.cs','Ui.cs','LunarPicker.cs','Editor.cs','MainWindow.cs','Actions.cs','Desktop.cs','Month.cs','Share.cs','DateTool.cs','Widget.cs','Preferences.cs','Looks.cs','CoverStore.cs','Progress.cs','Sheet.cs','Notice.cs','Startup.cs')
    $src+=@('SolarTerms.cs','VisitPlan.cs','VisitEditor.cs','VisitSunset.cs','VisitArt.cs','Visits.cs')
    if($Check) {
      $exe=Join-Path $output 'Smoke.exe'
      & "$fx\csc.exe" @opts /target:exe /main:Shiri.Smoke "/out:$exe" @src ..\test\Smoke.cs
    } else {
      $name=([char]0x62fe).ToString()+[char]0x65e5+' 1.5.1.exe'
      $exe=Join-Path $output $name
      & "$fx\csc.exe" @opts /target:winexe /main:Shiri.Program "/out:$exe" @src
    }
    if ($LASTEXITCODE -ne 0){ throw 'Build failed' }
    Get-Item -LiteralPath $exe | Select-Object Name, Length
} finally { Pop-Location }
