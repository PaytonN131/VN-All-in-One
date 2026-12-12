param([Parameter(Mandatory=$true)][string]$LunaDirectory)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $LunaDirectory).Path
if(!(Test-Path -LiteralPath (Join-Path $root 'LunaTranslator.exe'))){throw 'La carpeta no contiene LunaTranslator.exe.'}
$user=Join-Path $root 'userconfig'
$config=Join-Path $user 'config.json'
$extra=Join-Path $user 'extrahtml.html'
$controller=Join-Path $user 'vn-reading-controls.html'
$settings=Get-Content -LiteralPath $config -Raw -Encoding UTF8 | ConvertFrom-Json
$previous=if(Test-Path -LiteralPath $extra){[IO.File]::ReadAllText($extra)}else{''}
$begin='<!-- VN_READING_CUSTOM_START -->'
$end='<!-- VN_READING_CUSTOM_END -->'
if($previous.Contains($begin)){
    if(!$previous.Contains($end)){throw 'Hay una personalización anterior incompleta; no se modificó.'}
    $previous=[regex]::Replace($previous,'(?s)<!-- VN_READING_CUSTOM_START -->.*?<!-- VN_READING_CUSTOM_END -->','')
}
$snippet=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'extra-reading.html'))
$url=(New-Object Uri($controller)).AbsoluteUri
$snippet=$snippet.Replace('__VN_READING_URL__',$url)
$backup=Join-Path $user ('respaldo-brillo-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $backup | Out-Null
foreach($file in @($config,$extra,$controller)){if(Test-Path -LiteralPath $file){Copy-Item -LiteralPath $file -Destination $backup}}
$settings | Add-Member -NotePropertyName useextrahtml -NotePropertyValue $true -Force
$utf8=New-Object Text.UTF8Encoding($false)
try{
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'reading-controls.html') -Destination $controller -Force
    [IO.File]::WriteAllText($extra,$previous+"`n"+$snippet,$utf8)
    [IO.File]::WriteAllText($config,($settings | ConvertTo-Json -Depth 100),$utf8)
}catch{
    foreach($file in @($config,$extra,$controller)){$old=Join-Path $backup (Split-Path $file -Leaf);if(Test-Path -LiteralPath $old){Copy-Item -LiteralPath $old -Destination $file -Force}}
    throw
}
Write-Output 'Instalado mediante la personalización HTML admitida por Luna. No se cambiaron sus archivos internos.'
Write-Output 'Al abrir Luna verás el botón Brillo en la esquina superior derecha de su caja.'
