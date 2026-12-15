param(
    [Parameter(Mandatory=$true)][string]$ProgramDirectory,
    [string]$OutputDirectory,
    [string]$Rar = 'C:\Program Files\WinRAR\Rar.exe',
    [string]$Sfx = 'C:\Program Files\WinRAR\Default64.SFX'
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$program=(Resolve-Path -LiteralPath $ProgramDirectory).Path
$version=[regex]::Match((Get-Content -LiteralPath (Join-Path $root 'VersionInfo.cs') -Raw),'const string DisplayVersion = "([0-9.]+)"').Groups[1].Value
if($version -notmatch '^\d+\.\d+\.\d+$'){throw 'La versión no es válida.'}
if(!$OutputDirectory){$OutputDirectory=Join-Path $root ('entregas\'+$version)}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$output=(Resolve-Path -LiteralPath $OutputDirectory).Path
if($program -eq $root -or $output.StartsWith($program+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Separa la carpeta del programa de los fuentes y de la salida.'}
foreach($path in @($Rar,$Sfx)){if(!(Test-Path -LiteralPath $path -PathType Leaf)){throw "Falta la herramienta: $path"}}
foreach($file in @('NitidezVN.exe','WindowCapture.dll','ffmpeg.exe','ffprobe.exe','build-provenance.json','LEEME.txt','DEPENDENCIAS.txt','Verificar archivos.ps1','assets\NitidezVN.ico','Licencias\FFmpeg\LICENSE','Licencias\FFmpeg\README.txt')){
    if(!(Test-Path -LiteralPath (Join-Path $program $file) -PathType Leaf)){throw "Falta en la distribución: $file"}
}
foreach($file in @('ajustes.xml','sesion.log','diagnostico','userconfig')){if(Test-Path -LiteralPath (Join-Path $program $file)){throw "No empaquetes datos privados: $file"}}
foreach($file in Get-ChildItem -LiteralPath $program -Recurse -File){
    if($file.Extension -in '.exe','.dll' -and $file.Name -notin 'NitidezVN.exe','WindowCapture.dll','ffmpeg.exe','ffprobe.exe'){throw "Ejecutable inesperado: $($file.Name)"}
}
foreach($file in @('NitidezVN.exe','WindowCapture.dll')){if((Get-Item -LiteralPath (Join-Path $program $file)).VersionInfo.FileVersion -ne ($version+'.0')){throw "Versión incorrecta: $file"}}
$provenance=Get-Content -LiteralPath (Join-Path $program 'build-provenance.json') -Raw | ConvertFrom-Json
foreach($entry in $provenance.outputs){if($entry.path -notin 'NitidezVN.exe','WindowCapture.dll'){throw 'Salida de compilación inesperada.'};if((Get-FileHash -LiteralPath (Join-Path $program $entry.path)).Hash.ToLowerInvariant() -ne $entry.sha256){throw "La compilación cambió: $($entry.path)"}}
$files=@(Get-ChildItem -LiteralPath $program -Recurse -File | Where-Object Name -ne 'SHA256.json' | Sort-Object FullName | ForEach-Object{[ordered]@{path=$_.FullName.Substring($program.Length+1).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant()}})
[ordered]@{schema=1;product='VN All-in-One';version=$version;publisher='PaytonN131';files=$files} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $program 'SHA256.json') -Encoding UTF8
$exe=Join-Path $output ('Instalar Nitidez VN '+$version+'.exe')
$rarFile=Join-Path $output ('Nitidez.VN.'+$version+'.rar')
foreach($file in @($exe,$rarFile)){if(Test-Path -LiteralPath $file){throw "La entrega ya existe: $file"}}
$script=Join-Path $output 'instalador.txt'
@"
Path=%LOCALAPPDATA%\Programs\NitidezVN\$version
Title=Nitidez VN $version - Instalacion completa
Text
{
Pulsa Instalar. Se creara un acceso Nitidez VN $version en el escritorio.
Incluye FFmpeg y FFprobe. No descarga componentes ni necesita WinRAR en la otra PC.
Luna Translator es opcional. Si lo usas, abre Nitidez > Luna > Preparar Luna.
No cambia tus instalaciones anteriores ni modifica Luna durante esta instalacion.
Requiere Windows 10 22H2/11 x64 y .NET Framework 4.8.
Los clips requieren una NVIDIA compatible con NVENC y su controlador.
}
Setup=NitidezVN.exe
Silent=0
Overwrite=1
Shortcut=D,NitidezVN.exe,,Filtros y clips para novelas visuales,Nitidez VN $version,assets\NitidezVN.ico
Shortcut=P,NitidezVN.exe,Nitidez VN,Filtros y clips para novelas visuales,Nitidez VN $version,assets\NitidezVN.ico
"@ | Set-Content -LiteralPath $script -Encoding Ascii
Push-Location -LiteralPath $program
try{& $Rar a -ma5 -m3 -s -mt2 -md32m -idq "-sfx$Sfx" "-z$script" $exe '*';if($LASTEXITCODE -ne 0){throw 'No se pudo crear el instalador.'}}finally{Pop-Location}
& $Rar t -idq -mt2 $exe
if($LASTEXITCODE -ne 0){throw 'El instalador no pasó la comprobación de integridad.'}
$readme=Join-Path $output 'LEEME - Instalar.txt'
@"
NITIDEZ VN $version

Extrae el RAR y abre Instalar Nitidez VN $version.exe. Pulsa Instalar.
Se abre Nitidez y queda un acceso en el escritorio.
Puedes enviar solo el instalador EXE: no necesita WinRAR ni conexion para instalarse.
Incluye FFmpeg y FFprobe.

LUNA ES OPCIONAL
Si usas Luna Translator, abre Luna y entra en Nitidez > Luna > Preparar Luna.
Nitidez detecta su carpeta; tambien puedes elegir LunaTranslator.exe.
La primera vez cierra Luna y vuelve a pulsar Preparar. Se crea un respaldo,
se configura la personalizacion y se vuelve a abrir Luna. No necesitas scripts.
Si no usas Luna Translator, ignora esa seccion y sus indicadores.

Las luces verdes y rojas explican que esta conectado o que falta preparar.
Windows 10 22H2/11 x64, .NET Framework 4.8. Clips: NVIDIA compatible con NVENC.
"@ | Set-Content -LiteralPath $readme -Encoding Ascii
Push-Location -LiteralPath $output
try{& $Rar a -ma5 -m0 -mt2 -idq $rarFile ([IO.Path]::GetFileName($exe)) ([IO.Path]::GetFileName($readme));if($LASTEXITCODE -ne 0){throw 'No se pudo crear el RAR.'}}finally{Pop-Location}
& $Rar t -idq -mt2 $rarFile
if($LASTEXITCODE -ne 0){throw 'El RAR no pasó la comprobación de integridad.'}
foreach($file in @($exe,$rarFile)){((Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($file)) | Set-Content -LiteralPath ($file+'.sha256') -Encoding Ascii}
Write-Output "Instalador: $exe"
Write-Output "RAR: $rarFile"
