param([string]$BinaryDirectory = (Join-Path $PSScriptRoot 'dist'), [string]$Destination)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$binaries = (Resolve-Path -LiteralPath $BinaryDirectory).Path
$version = [regex]::Match((Get-Content -LiteralPath (Join-Path $root 'VersionInfo.cs') -Raw), 'const string DisplayVersion = "([0-9.]+)"').Groups[1].Value
if (!$Destination) { $Destination = Join-Path $root ('entregas\VN-All-in-One-' + $version + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss')) }
if (Test-Path -LiteralPath $Destination) { throw 'La carpeta de entrega ya existe. Elige otra para conservarla.' }
$expected = Get-Content -LiteralPath (Join-Path $binaries 'build-provenance.json') -Raw | ConvertFrom-Json
foreach ($entry in $expected.outputs) {
    if ($entry.path -notin @('NitidezVN.exe','WindowCapture.dll')) { throw 'Salida inesperada en el registro de compilación.' }
    if ((Get-FileHash -LiteralPath (Join-Path $binaries $entry.path)).Hash -ne $entry.sha256) { throw "La salida cambió después de compilar: $($entry.path)" }
}
if (@($expected.outputs).Count -ne 2 -or @($expected.outputs.path | Select-Object -Unique).Count -ne 2) { throw 'Faltan salidas de compilación.' }
foreach ($name in @('NitidezVN.exe','WindowCapture.dll')) {
    if ((Get-Item -LiteralPath (Join-Path $binaries $name)).VersionInfo.FileVersion -ne ($version + '.0')) { throw "La versión no coincide: $name" }
}
$folder = Join-Path $Destination 'VN All-in-One'
New-Item -ItemType Directory -Path (Join-Path $folder 'assets') -Force | Out-Null
foreach ($name in @('NitidezVN.exe','WindowCapture.dll','build-provenance.json')) { Copy-Item -LiteralPath (Join-Path $binaries $name) -Destination $folder }
foreach ($name in @('NitidezVN.ico','CREDITOS.md')) { Copy-Item -LiteralPath (Join-Path $binaries "assets\$name") -Destination (Join-Path $folder 'assets') }
foreach ($name in @('Verificar archivos.ps1','Preparar FFmpeg.cmd','DEPENDENCIAS.txt')) { Copy-Item -LiteralPath (Join-Path $root $name) -Destination $folder }
$readme = Join-Path $root 'README.md'
if (!(Test-Path -LiteralPath $readme)) { $readme = Join-Path $root 'LEEME.md' }
Copy-Item -LiteralPath $readme -Destination (Join-Path $folder 'LEEME.md')
$luna=Join-Path $root 'integrations\luna'
if(Test-Path -LiteralPath $luna){
    $lunaOut=Join-Path $folder 'Luna - Brillo'
    New-Item -ItemType Directory -Path $lunaOut | Out-Null
    foreach($name in @('Instalar ajustes.ps1','reading-controls.html','extra-reading.html','LEEME.md')){
        Copy-Item -LiteralPath (Join-Path $luna $name) -Destination $lunaOut
    }
}
$files = @(Get-ChildItem -LiteralPath $folder -Recurse -File | Sort-Object FullName | ForEach-Object {
    [ordered]@{path=$_.FullName.Substring($folder.Length+1).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
})
[ordered]@{schema=1;product='VN All-in-One';version=$version;publisher='PaytonN131';files=$files} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $folder 'SHA256.json') -Encoding UTF8
& (Join-Path $root 'Verificar archivos.ps1') -Folder $folder
$zip = Join-Path $Destination ('VN-All-in-One-' + $version + '.zip')
Compress-Archive -LiteralPath $folder -DestinationPath $zip -CompressionLevel Optimal
$zipHash = (Get-FileHash -LiteralPath $zip).Hash.ToLowerInvariant()
($zipHash + '  ' + [IO.Path]::GetFileName($zip)) | Set-Content -LiteralPath ($zip + '.sha256') -Encoding Ascii
Write-Output "Paquete: $zip"
Write-Output "SHA-256: $zipHash"
