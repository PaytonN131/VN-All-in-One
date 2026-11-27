# Validación 4.6.1

- Dos compilaciones finales en directorios de salida distintos: mismo SHA-256 para NitidezVN.exe y WindowCapture.dll.
- Datos del EXE y DLL: versión 4.6.1.0, producto VN All-in-One y editor PaytonN131. El EXE muestra la descripción de las funciones y versión informativa 4.6.1.
- Representación de Acerca de a 880×620 y 1080×860; siete secciones y navegación lateral con desplazamiento en ventanas pequeñas.
- Exportación de un segundo de PCM a MP3 mediante pipe.
- Creación de MP4 local con medios sintéticos, consulta de duración con FFprobe y recorte con h264_nvenc mediante las clases de la aplicación.
- Rechazo de una entrada SFTP por la lista de protocolos permitidos, antes de conectarse.
- Paquete con lista explícita de nueve archivos y su manifiesto. Comprobación de huellas correcta; una modificación controlada de los créditos fue detectada y después restaurada.
- Scripts de compilación y distribución sin errores de sintaxis en PowerShell.

No se ejecutó un análisis antivirus ni se envió la nueva versión a VirusTotal u otro proveedor. Las detecciones anteriores no se dan por resueltas. No se abrió ControlWindow ni se comprobó esta actualización durante una partida real. No se cambió la versión instalada de FFmpeg ni la configuración de Windows o de los antivirus.

Las huellas de la entrega están en SHA256SUMS.txt. Son pruebas de integridad respecto a una lista obtenida de una fuente de confianza; no son una firma de código ni una certificación de seguridad.
