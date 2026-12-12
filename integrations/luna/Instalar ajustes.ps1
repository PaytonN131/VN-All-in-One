param([Parameter(Mandatory=$true)][string]$LunaDirectory)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $LunaDirectory).Path
if(!(Test-Path -LiteralPath (Join-Path $root 'LunaTranslator.exe'))){throw 'La carpeta no contiene LunaTranslator.exe.'}
$user=Join-Path $root 'userconfig'
$config=Join-Path $user 'config.json'
$extra=Join-Path $user 'extrahtml.html'
$controller=Join-Path $user 'vn-reading-controls.html'
$uiFile=Join-Path $user 'ui_settings.json'
$backgroundFile=Join-Path $user 'vn-reading-background.json'
$bridgeFile=Join-Path $user 'vn-reading-settings.js'
$settings=Get-Content -LiteralPath $config -Raw -Encoding UTF8 | ConvertFrom-Json
$ui=Get-Content -LiteralPath $uiFile -Raw -Encoding UTF8 | ConvertFrom-Json
if(Test-Path -LiteralPath $backgroundFile){
    $background=Get-Content -LiteralPath $backgroundFile -Raw -Encoding UTF8 | ConvertFrom-Json
}else{
    $color=[string]$ui.backcolor
    if($color -notmatch '^#[0-9a-fA-F]{6}$'){$color='#ffaaff'}
    $red=[Convert]::ToInt32($color.Substring(1,2),16);$green=[Convert]::ToInt32($color.Substring(3,2),16);$blue=[Convert]::ToInt32($color.Substring(5,2),16)
    $opacity=[Math]::Min(1.0,[Math]::Max(0.0,([double]$ui.transparent/100.0)))
    if($ui.backtransparent){$opacity=0.0}elseif(!$ui.transparent_EX){$opacity=[Math]::Max((1.0/255.0),$opacity)}
    $zoom=[double]$settings.ZoomFactor2;if($zoom -le 0){$zoom=1}
    $background=[ordered]@{color=('rgba({0},{1},{2},{3})' -f $red,$green,$blue,$opacity.ToString('0.########',[Globalization.CultureInfo]::InvariantCulture));radius=[Math]::Max(0.0,([double]$ui.yuanjiao_r/$zoom))}
}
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
$snippet=$snippet.Replace('__VN_READING_BACKGROUND__',($background | ConvertTo-Json -Compress))
$backup=Join-Path $user ('respaldo-brillo-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $backup | Out-Null
foreach($file in @($config,$extra,$controller,$uiFile,$backgroundFile,$bridgeFile)){if(Test-Path -LiteralPath $file){Copy-Item -LiteralPath $file -Destination $backup}}
$settings | Add-Member -NotePropertyName useextrahtml -NotePropertyValue $true -Force
# Draw the same colored background inside WebView so its RGB can be adjusted
# without dimming the translated glyphs through window opacity.
$ui | Add-Member -NotePropertyName backtransparent -NotePropertyValue $true -Force
$ui | Add-Member -NotePropertyName transparent_EX -NotePropertyValue $true -Force
$utf8=New-Object Text.UTF8Encoding($false)
try{
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'reading-controls.html') -Destination $controller -Force
    if(!(Test-Path -LiteralPath $bridgeFile)){[IO.File]::WriteAllText($bridgeFile,'window.VNReadingApplySettings(null);',$utf8)}
    [IO.File]::WriteAllText($extra,$previous+"`n"+$snippet,$utf8)
    [IO.File]::WriteAllText($config,($settings | ConvertTo-Json -Depth 100),$utf8)
    [IO.File]::WriteAllText($uiFile,($ui | ConvertTo-Json -Depth 100),$utf8)
    [IO.File]::WriteAllText($backgroundFile,($background | ConvertTo-Json),$utf8)
}catch{
    foreach($file in @($config,$extra,$controller,$uiFile,$backgroundFile)){$old=Join-Path $backup (Split-Path $file -Leaf);if(Test-Path -LiteralPath $old){Copy-Item -LiteralPath $old -Destination $file -Force}}
    throw
}
Write-Output 'Instalado mediante la personalización HTML admitida por Luna. No se cambiaron sus archivos internos.'
Write-Output 'Los ajustes están en Nitidez > Luna. La caja de traducción no muestra botones.'
