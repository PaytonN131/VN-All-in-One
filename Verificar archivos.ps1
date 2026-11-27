param([string]$Folder = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$base = (Resolve-Path -LiteralPath $Folder).Path
$manifest = Get-Content -LiteralPath (Join-Path $base 'SHA256.json') -Raw | ConvertFrom-Json
if ($manifest.schema -ne 1 -or !$manifest.files.Count) { throw 'Lista de archivos no válida.' }
$seen = @{}
foreach ($entry in $manifest.files) {
    $relative = [string]$entry.path
    if ([IO.Path]::IsPathRooted($relative) -or ($relative -split '[/\\]') -contains '..' -or $relative.Contains(':')) { throw 'La lista contiene una ruta no válida.' }
    if ($seen.ContainsKey($relative)) { throw "Archivo repetido en la lista: $relative" }
    $seen[$relative] = $true
    $file = Join-Path $base $relative
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Falta el archivo: $relative" }
    if ($entry.sha256 -notmatch '^[a-fA-F0-9]{64}$' -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.sha256) { throw "El archivo cambió: $relative" }
}
foreach ($file in Get-ChildItem -LiteralPath $base -Recurse -File) {
    $relative = $file.FullName.Substring($base.Length + 1).Replace('\','/')
    if ($file.Extension -in @('.exe','.dll','.cmd','.bat','.ps1') -and !$seen.ContainsKey($relative)) { throw "Hay un ejecutable o script fuera de la lista: $relative" }
}
Write-Output "Correcto: $($manifest.files.Count) archivos coinciden con sus huellas SHA-256."
Write-Output 'Esto comprueba cambios respecto a la lista; no es un análisis antivirus ni acredita quién publicó el paquete.'
