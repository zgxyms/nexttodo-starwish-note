$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'The Windows .NET Framework C# compiler is missing.' }
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$references = @('System.dll','System.Core.dll','System.Web.Extensions.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Xaml.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
$out = Join-Path $dist 'StarwishNote.exe'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/out:$out" "/win32manifest:$PSScriptRoot\app.manifest" "/win32icon:$PSScriptRoot\assets\starwish-note.ico" $references "$PSScriptRoot\Core.cs" "$PSScriptRoot\App.cs" "$PSScriptRoot\Design.cs" "$PSScriptRoot\NoteChrome.cs" "$PSScriptRoot\Appearance.cs" "$PSScriptRoot\NoteWindowV2.cs" "$PSScriptRoot\IntegrationProbe.cs"
if ($LASTEXITCODE -ne 0) { throw "C# compilation failed: $LASTEXITCODE" }
Get-Item -LiteralPath $out | Select-Object FullName,Length
$setup = Join-Path $dist 'StarwishNoteSetup.exe'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/out:$setup" "/win32manifest:$PSScriptRoot\app.manifest" "/win32icon:$PSScriptRoot\assets\starwish-note.ico" "/resource:$out,StarwishNotePayload.exe" $references "$PSScriptRoot\Installer.cs"
if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed: $LASTEXITCODE" }
Get-Item -LiteralPath $setup | Select-Object FullName,Length
