# Luna sin controles superpuestos en 4.8.3

Los ajustes manuales están en **Nitidez > Luna**. Se eliminaron de la caja de traducción el botón, los menús, los atajos y las zonas de clic añadidas anteriormente. La personalización de Luna solo contiene un proveedor invisible de valores y el fondo ajustable.

El fondo nativo de Luna no recibía el filtro HTML. Se conserva su color, transparencia y radio en un archivo privado y se dibuja dentro de la personalización, junto al texto. El fondo nativo se configura como transparente mediante los ajustes admitidos de Luna; no se modifican archivos internos ni comprobaciones de integridad.

Además, las exclusiones rectangulares del filtro mostraban el juego original, más brillante, bajo las zonas transparentes de Luna. Cuando las ventanas de Luna están siempre encima, Nitidez coloca su superposición debajo de ellas y conserva la imagen filtrada bajo todo el recuadro. Si Windows no admite ese orden o Luna no está siempre encima, se conserva la protección anterior para no tapar su texto.

Comprobaciones del 12 de diciembre de 2026:

- Ventanas sintéticas: debajo de una capa de Luna al 50 %, el píxel resultante pasó del valor sin filtro (130,80,80) al esperado con filtro (110,54,54). Sin captura continua de Luna durante el juego.
- JavaScript: mismo filtro para texto y fondo, transparencia conservada, valores acotados, restauración y proveedor sin controles visibles. Comunicación mediante un archivo local, sin servidor ni Internet.
- Escritura de ajustes: reemplazo atómico y preservación del contenido anterior si el archivo está bloqueado.
- PNG, MP4 de 60 fotogramas, composición, recorte al juego, protección de fuentes y persistencia de interfaz comprobados con ventanas y archivos sintéticos.

Dota 2 quedó fuera de todas las pruebas. Los respaldos y preferencias privadas de Luna no se incluyen en el repositorio ni en el paquete.
