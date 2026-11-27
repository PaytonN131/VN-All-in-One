@echo off
where winget >nul 2>&1
if errorlevel 1 (
    echo No se encontro WinGet. Consulta la edicion Full en https://www.gyan.dev/ffmpeg/builds/
    pause
    exit /b 1
)
echo Se instalara FFmpeg Full desde el paquete Gyan.FFmpeg de WinGet.
echo Si ya esta instalado, comprueba las actualizaciones con winget upgrade --id Gyan.FFmpeg --exact --source winget
choice /C SN /N /M "Continuar con la instalacion [S/N]? "
if errorlevel 2 exit /b 0
winget install --id Gyan.FFmpeg --exact --source winget
if errorlevel 1 (
    echo Consulta el mensaje de WinGet. No se cambiaron las protecciones de Windows.
) else (
    echo Cierra y vuelve a abrir Nitidez VN.
)
pause
