# Validación 4.7.0

- Dos compilaciones finales con las mismas entradas y herramientas: EXE y DLL idénticos en ambas salidas.
- ClipWorkflowProbe: medios sintéticos de 320×180 y 60 FPS, con almacenamiento aislado y ventanas sin activación. No selecciona ni captura un juego del usuario.
- Reproducción desde el cursor en lugar de volver siempre al inicio; conservación de la posición relativa después de guardar. Duración fraccionaria contrastada con FFprobe.
- Nombre editable pese al estilo general de los campos de atajos. Cambiar solo el nombre conserva exactamente los bytes del vídeo.
- Recorte de 0,5 a 1,8 segundos: un único MP4 final de aproximadamente 1,3 segundos, sin la copia de entrada ni un temporal restante tras el guardado correcto.
- Colisiones protegidas. Archivo original bloqueado: reemplazo rechazado sin alterar sus datos. Temporal bloqueado: reversión del nombre original. Confirmación posterior correcta sin archivos finales duplicados.
- Acceso al último clip visible al terminar. Representación de los paneles modificados a 880×620 y del editor con vista previa amplia y proporción conservada.
- Doce opciones de estilo, incluidos Personalizado y cinco opciones nuevas. Guardado y recuperación del estilo personal y persistencia en XML.
- Buffers WAV válidos de inicio, éxito y error. SoundFeedbackProbe los reproduce mediante SoundPlayer.PlaySync sin excepciones de Windows. No se verificó subjetivamente su volumen ni su audibilidad durante una partida.
- Paquete con lista explícita de archivos, manifiesto SHA-256, ZIP y RAR. Prueba de integridad RAR correcta. El ejecutable instalado coincide con la entrega y ajustes.xml permaneció sin cambios durante la copia.

No se hizo una prueba completa durante una partida real ni se inició un análisis antivirus. La actualización no se envió a VirusTotal ni certifica ausencia de detecciones. Las rutas de captura, el filtro GPU, la resolución del juego y el perfil de codificación mantienen su funcionamiento previo. El recorte sigue usando el perfil de alta calidad, con recodificación cuando se modifica el tramo; no se presenta como compresión sin pérdida.

Durante un recorte se necesita espacio para el archivo temporal junto al original; después de confirmar el guardado queda un solo MP4 final. El reemplazo depende de que Windows permita modificar el archivo. Si está abierto o bloqueado por otro programa, se informa el error y se conserva el contenido previo.

Las huellas de la entrega están en SHA256SUMS.txt. No son una firma de código ni una certificación de seguridad.
