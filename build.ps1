param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'dist'), [switch]$IncludeTestWindow)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (!(Test-Path -LiteralPath $OutputDirectory)) { New-Item -ItemType Directory -Path $OutputDirectory | Out-Null }
$out = (Resolve-Path -LiteralPath $OutputDirectory).Path
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
$csc = Join-Path $vs 'MSBuild\Current\Bin\Roslyn\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Falta el compilador C# de Visual Studio Build Tools (Roslyn).' }
if ((Get-AuthenticodeSignature -LiteralPath $csc).Status -ne 'Valid') { throw 'No se pudo validar la firma del compilador C#.' }
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = @('System.dll','System.Core.dll','System.Xml.dll','System.Xaml.dll','System.Drawing.dll','System.Web.Extensions.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll','WPF\WindowsFormsIntegration.dll') | ForEach-Object { '/r:' + (Join-Path $fx $_) }
& "$root\build-capture.ps1" -OutputDirectory $out
$sourceNames = @('VersionInfo.cs','NitidezVN.cs','GameAudio.cs','AudioClips.cs','SceneFiles.cs','SceneControls.cs','SceneEditor.cs','ActionSounds.cs','LunaOptions.cs','LunaReadingControls.cs','LunaSetup.cs','ImageStyles.cs','WindowDisplay.cs','PreparedScene.cs','Shortcuts.cs','CaptureFiles.cs','EditorLayout.cs')
$sources = $sourceNames | ForEach-Object { Join-Path $root $_ }
$options = @('/nologo','/target:winexe','/platform:x64','/optimize+','/deterministic+','/langversion:5','/codepage:65001',"/pathmap:$root=/_/VN-All-in-One","/resource:$root\Interfaz.xaml,Interfaz.xaml","/resource:$root\integrations\luna\extra-reading.html,LunaExtraReading.html","/resource:$root\integrations\luna\reading-controls.html,LunaReadingController.html","/win32icon:$root\assets\NitidezVN.ico","/win32manifest:$root\app.manifest")
& $csc $options "/out:$out\NitidezVN.exe" $refs $sources
if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar Nitidez VN.' }
if ($IncludeTestWindow) {
    & $csc $options "/out:$out\PruebaVN.exe" $refs $sources
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar la ventana de prueba.' }
}
$assets = Join-Path $out 'assets'
if (!(Test-Path -LiteralPath $assets)) { New-Item -ItemType Directory -Path $assets | Out-Null }
foreach ($name in @('NitidezVN.ico','CREDITOS.md')) {
    $from = Join-Path $root "assets\$name"
    $to = Join-Path $assets $name
    if ([IO.Path]::GetFullPath($from) -ne [IO.Path]::GetFullPath($to)) { Copy-Item -LiteralPath $from -Destination $to -Force }
}
$inputs = @($sourceNames) + @('WindowCapture.cpp','Interfaz.xaml','app.manifest','assets/NitidezVN.ico','build.ps1','build-capture.ps1','integrations/luna/extra-reading.html','integrations/luna/reading-controls.html')
$inputHashes = @($inputs | ForEach-Object { [ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $root $_) -Algorithm SHA256).Hash.ToLowerInvariant()} })
$compiler = Get-Item -LiteralPath $csc
$nativeToolchain = Get-Content -LiteralPath (Join-Path $out 'native-toolchain.json') -Raw | ConvertFrom-Json
$provenance = [ordered]@{
    schema=1
    managedCompiler=[ordered]@{name='Microsoft Roslyn C#';version=$compiler.VersionInfo.FileVersion;sha256=(Get-FileHash -LiteralPath $csc).Hash.ToLowerInvariant()}
    nativeCompiler=$nativeToolchain
    managedBuild='deterministic; x64; optimized; C# 5; .NET Framework 4.8; no obfuscator or packer'
    inputs=$inputHashes
    outputs=@(@('NitidezVN.exe','WindowCapture.dll') | ForEach-Object { [ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $out $_)).Hash.ToLowerInvariant()} })
}
$provenance | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $out 'build-provenance.json') -Encoding UTF8
Write-Output "Compilado: $out\NitidezVN.exe"
