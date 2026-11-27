# Seguridad de la distribución

La versión 4.6.1 identifica al editor como PaytonN131, incluye información de versión en el ejecutable y la biblioteca, y registra las entradas y herramientas de compilación. No usa un ofuscador, un empaquetador del ejecutable ni un certificado creado por el propio proyecto para aparentar confianza.

Los paquetes nuevos se crean mediante una lista explícita de archivos. No incluyen ajustes personales, sesiones, capturas, grabaciones, copias antiguas ni programas de prueba. `SHA256.json` y `Verificar archivos.ps1` permiten detectar diferencias respecto a esa lista. Un atacante que sustituyera tanto los archivos como la lista podría generar otras huellas: hay que obtener el paquete y su huella desde una fuente de confianza.

La compilación utiliza Roslyn con `/deterministic+` y una ruta de origen estable. La biblioteca C++ utiliza `/Brepro`. Se comprobaron dos compilaciones en carpetas distintas con los mismos compiladores, SDK e idénticas entradas: ambos binarios coincidieron. Esto no garantiza coincidencia usando otra versión del compilador, SDK o dependencias. `build-provenance.json` registra versiones y SHA-256 de entradas y salidas, sin rutas personales.

Las llamadas a FFmpeg y FFprobe permiten únicamente los protocolos `file` y `pipe`. Se conservan los archivos locales, los canales de captura y la exportación; no se habilitan SFTP ni HTTP. Esto reduce exposición a funciones de red innecesarias, pero no sustituye las actualizaciones de FFmpeg. Véase `DEPENDENCIAS.txt`.

## Detecciones pendientes

La compilación 4.6 anterior con SHA-256 `d709f8abd037284b51e642cf123d7b88cb69884a35d21bcb510cc0eb31933e5f` recibió dos detecciones en VirusTotal. La comparación estática y los resultados locales favorecieron la hipótesis de falso positivo; no hubo confirmación del proveedor. Estos cambios no resuelven ni certifican retrospectivamente esa detección. No se ha comprobado que la versión 4.6.1 deje de ser detectada.

No desactives el antivirus, no restaures archivos en cuarentena y no añadas exclusiones para instalar esta aplicación. Una huella válida y la información del editor no son garantías de ausencia de malware. No envíes contraseñas, claves ni registros privados al comunicar un problema.
