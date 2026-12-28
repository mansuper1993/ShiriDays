$ErrorActionPreference='Stop'
$base=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if(!(Test-Path $base)){ $base=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$files=@('Core.cs','SolarTerms.cs','Ui.cs','LunarPicker.cs','Editor.cs','Looks.cs','Sheet.cs','Notice.cs')
$res=@('mark.png','coast.png','peaks.png','dusk.png','spring.png','love.png','birthday.png','exam.png','Editor.xaml','Styles.xaml') | ForEach-Object {"/resource:src\$_,$_"}
$refs=@("System.Xaml", "System.Web.Extensions","WPF\PresentationCore","WPF\PresentationFramework","WPF\WindowsBase") | ForEach-Object {"/reference:$base\$_.dll"}
$src=$files | ForEach-Object {"src\$_"}
& "$base\csc.exe" /nologo /target:exe /out:test\EditorTest.exe /codepage:65001 @refs @res @src test\EditorTest.cs
if($LASTEXITCODE -eq 0){ & './test/EditorTest.exe' }
