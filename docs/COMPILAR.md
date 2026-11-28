# Compilar Nitidez VN

Se necesitan Visual Studio Build Tools con C++ de escritorio, Windows SDK y el compilador C# Roslyn de MSBuild. La aplicación sigue usando .NET Framework 4.8; no se requiere instalar .NET moderno para ejecutarla. La firma del compilador C# se valida antes de compilar.

Desde PowerShell, en la carpeta del código:

```powershell
.\build.ps1 -OutputDirectory .\dist
& '.\Crear paquete.ps1' -BinaryDirectory .\dist
```

El paquete se genera en una carpeta nueva dentro de entregas, con un ZIP, su huella y una carpeta portable. No se sobrescriben entregas anteriores. Solo se copian el EXE, la DLL, icono/créditos, instrucciones, registro de compilación y scripts de preparación/verificación. No se distribuye FFmpeg ni datos personales.

Mantén WindowCapture.dll y assets junto al ejecutable. Para incluir la ventana sintética PruebaVN.exe usa `-IncludeTestWindow` al compilar; queda fuera del paquete. No se ejecuta la aplicación al compilar o empaquetar.

Para verificar el paquete extraído, ejecuta `& '.\Verificar archivos.ps1'` dentro de su carpeta. Comprueba huellas y rechaza ejecutables o scripts adicionales. No es un análisis antivirus. Si FFmpeg se añade manualmente después, deberá revisarse y documentarse por separado; el verificador avisará de ese ejecutable adicional.

`build-provenance.json` registra entradas y herramientas. Dos compilaciones con las mismas entradas y compiladores deben producir los mismos binarios. Verifica sus SHA-256 antes de publicar. No se afirma reproducibilidad entre toolchains diferentes. Consulta SECURITY.md y DEPENDENCIAS.txt para los límites de estas medidas.

Los programas en pruebas se compilan con las mismas referencias y archivos que build.ps1 (incluido VersionInfo.cs), seleccionando su clase como punto de entrada. UiWorkflowProbe verifica los siete paneles y la captura por juego; EditorSaveProbe comprueba el guardado de audio y vídeo con nombres elegidos; StorageProbe comprueba nombres y carpetas. ReleaseVerificationProbe no abre ControlWindow ni registra atajos: representa Acerca de a dos tamaños, exporta un segundo de MP3 por pipe, crea un MP4 local, consulta duración, recorta con NVENC y comprueba el rechazo inmediato de SFTP. Solo usa medios sintéticos de prueba y necesita FFmpeg Full y una GPU NVIDIA para el recorte.

El icono aportado al proyecto se describe en assets/CREDITOS.md.

Para ejecutar pruebas sin tocar tus archivos, compila los programas de pruebas con /define:NITIDEZ_TESTS y establece NITIDEZ_TEST_STORAGE a una carpeta temporal del proyecto. Esa variable solo se admite en las compilaciones de prueba; el ejecutable normal usa la carpeta de usuario. QualityEncodingProbe compara la codificación con una referencia de texto y líneas. StorageMigrationProbe comprueba la migración de Videos a Clips en carpetas de prueba.


ClipWorkflowProbe verifica el flujo 4.7 con medios sintéticos y un editor oculto: reproducción desde el cursor, posición relativa tras recortar, duración fraccionaria, renombrado sin recodificación y un único MP4 final. También prueba colisiones, reemplazo bloqueado y reversión del nombre. Comprueba los WAV de confirmación, los estilos y la persistencia del estilo personal. Usa /define:NITIDEZ_TESTS y NITIDEZ_TEST_STORAGE para aislar los archivos; incluye todos los .cs enumerados en build-provenance.json y el archivo de la prueba. No selecciona un juego ni comprueba auditivamente los altavoces.
