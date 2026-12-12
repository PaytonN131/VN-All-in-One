# Comprobaciones de 4.8.0

Realizadas el 11 de diciembre de 2026. No se seleccionó, capturó ni interactuó con Dota 2.

- Una captura directa de Luna Translator conservó su transparencia y sus colores premultiplicados; no contenía el fondo del escritorio.
- Con ventanas sintéticas se verificaron la mezcla GPU, transparencia, atenuación independiente y desactivación. El juego conserva su imagen fuera de Luna.
- La presentación GPU sigue funcionando al reducir la resolución del filtro; Luna se compone a la resolución física de la ventana de salida.
- Se generaron PNG mediante `PreparedScene`, con detección de Luna por proceso, y MP4 de 60 fotogramas con traducción animada mediante la misma ruta nativa de composición usada por los clips.
- Se comprobó el recorte de Luna cuando queda parcialmente fuera del juego. Una fuente protegida con exclusión de captura fue rechazada; desactivar su inclusión permitió seguir capturando el juego.
- Se revisaron ocho secciones en tamaños de interfaz de 1080 y 880 píxeles, opciones de Luna inicialmente apagadas, persistencia independiente, atajos y captura integrada.
- El editor conserva reproducción desde el cursor, renombrado sin recodificación, recorte en un único archivo y protección ante colisiones o archivos bloqueados.

La novela y Luna se cerraron durante el trabajo. No se completó una partida real con la nueva adaptación de brillo, ni una prueba manual de clics y teclado sobre esa composición. La superposición mantiene los estilos de paso de clics y de no activación existentes. La adaptación en vivo requiere uno de los modos GPU; el modo Escritorio informa de esa limitación.

Las opciones no cambian archivos, estilos ni ajustes de Luna o del juego. No usan inyección ni modelos de IA. La captura opcional de Luna agrega recursos de GPU y su coste depende del tamaño de su ventana y de los FPS. Al desactivarla se liberan sus sesiones de captura.
