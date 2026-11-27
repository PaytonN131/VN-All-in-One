param([string]$OutputDirectory = $PSScriptRoot, [switch]$TestHooks)
$ErrorActionPreference = 'Stop'
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vc = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$vc) { throw 'Se requieren Visual Studio Build Tools C++ y Windows SDK para compilar WindowCapture.dll.' }
$out = (Resolve-Path -LiteralPath $OutputDirectory).Path
$envScript = Join-Path $vc 'VC\Auxiliary\Build\vcvars64.bat'
$cmd = Join-Path $out 'compilar-captura.cmd'
$defines = if ($TestHooks) { '/DNITIDEZ_CAPTURE_TESTS' } else { '' }
$info = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'VersionInfo.cs') -Raw
$version = [regex]::Match($info, 'const string Version = "([0-9.]+)"').Groups[1].Value
if ($version -notmatch '^\d+\.\d+\.\d+\.\d+$') { throw 'Versión de aplicación no válida.' }
$resource = Join-Path $out 'VersionInfo.rc'
@"
#include <winver.h>
1 VERSIONINFO
 FILEVERSION $($version.Replace('.',','))
 PRODUCTVERSION $($version.Replace('.',','))
 FILEFLAGSMASK VS_FFI_FILEFLAGSMASK
 FILEFLAGS 0
 FILEOS VOS_NT_WINDOWS32
 FILETYPE VFT_DLL
BEGIN
 BLOCK "StringFileInfo"
 BEGIN
  BLOCK "040904b0"
  BEGIN
   VALUE "CompanyName", "PaytonN131"
   VALUE "FileDescription", "VN All-in-One - captura y filtros GPU"
   VALUE "FileVersion", "$version"
   VALUE "InternalName", "WindowCapture"
   VALUE "OriginalFilename", "WindowCapture.dll"
   VALUE "ProductName", "VN All-in-One"
   VALUE "ProductVersion", "$version"
   VALUE "LegalCopyright", "Copyright 2026 PaytonN131"
  END
 END
 BLOCK "VarFileInfo"
 BEGIN
  VALUE "Translation", 0x0409, 1200
 END
END
"@ | Set-Content -LiteralPath $resource -Encoding UTF8
@"
@echo off
call "$envScript" >nul
if errorlevel 1 exit /b 1
rc /nologo /c 65001 /fo "$out\VersionInfo.res" "$resource"
if errorlevel 1 exit /b 1
cl /nologo /Bv /std:c++20 /EHsc /O2 /MT /Brepro /LD $defines "$PSScriptRoot\WindowCapture.cpp" "$out\VersionInfo.res" /Fo:"$out\WindowCapture.obj" /link /Brepro /OUT:"$out\WindowCapture.dll" /IMPLIB:"$out\WindowCapture.lib" d3d11.lib d3dcompiler.lib dwmapi.lib runtimeobject.lib ole32.lib oleaut32.lib shell32.lib user32.lib
exit /b %errorlevel%
"@ | Set-Content -LiteralPath $cmd -Encoding Ascii
& cmd.exe /d /c $cmd
if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar WindowCapture.dll.' }
$compilerPath = Get-ChildItem -LiteralPath (Join-Path $vc 'VC\Tools\MSVC') -Directory | Sort-Object Name -Descending | Select-Object -First 1 | ForEach-Object { Join-Path $_.FullName 'bin\Hostx64\x64\cl.exe' }
[ordered]@{name='Microsoft C++';version=(Get-Item -LiteralPath $compilerPath).VersionInfo.FileVersion;sha256=(Get-FileHash -LiteralPath $compilerPath).Hash.ToLowerInvariant()} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'native-toolchain.json') -Encoding UTF8
