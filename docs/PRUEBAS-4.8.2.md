# Brillo manual de Luna en 4.8.2

Comprobado el 12 de diciembre de 2026. Dota 2 quedó fuera de todo el trabajo.

Nitidez conserva la opción de incluir Luna al guardar PNG y clips. Se retiraron la opción de adaptar su brillo durante el juego, su ajuste automático y la captura continua de Luna mientras no se exporta una imagen ni se graba un clip. Los ajustes antiguos de adaptación se ignoran.

El control manual usa HTML personalizado, una función ya admitida por esta instalación de Luna. Se ensayó una integración Python, pero se descartó al detectar el aviso de integridad de Luna. Los dos archivos internos modificados durante esa prueba se restauraron exactamente desde sus respaldos; el módulo añadido se retiró. No se desactivó ninguna comprobación de integridad. La instalación final solo utiliza `userconfig/extrahtml.html`, `userconfig/vn-reading-controls.html` y activa `useextrahtml`.

Pruebas realizadas:

- JavaScript: controles, límites, presets, guardado y restauración; mensajes aceptados solo desde el panel; brillo mediante CSS sin alterar opacidad, fuente ni contorno del texto.
- Luna real: inició sin aviso de integridad, apareció el botón Brillo, se abrió el panel compacto, Noche guardó 60 % / 100 % / 85 %, y los valores reaparecieron tras cerrar y abrir Luna. Finalmente se restauró Original (100 % en los tres controles) y se cerró el panel.
- Nitidez: PNG integrado, MP4 de 60 fotogramas con Luna, transparencia, recorte al área del juego, fuentes protegidas, paneles, atajos y persistencia comprobados con ventanas y archivos sintéticos.
- Las configuraciones privadas no se publican. Los respaldos de Luna permanecen en su carpeta local. El paquete incluye únicamente el complemento genérico y su instalador.

El panel necesita el motor WebView que ya utiliza este Luna. Los valores se guardan en sus datos locales de WebView; borrarlos o cambiar la ubicación de la instalación puede restablecer el ajuste. La captura real de Luna durante una exportación puede mostrar el indicador de Windows; ya no se abre una captura continua para adaptar su brillo mientras juegas.
