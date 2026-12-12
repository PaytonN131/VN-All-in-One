# Brillo en Luna

Agrega el botón **☀ Brillo** en la esquina superior derecha de la caja de Luna Translator. Ábrelo para ajustar brillo, contraste y color, o elegir **Original**, **Suave** o **Noche**. Pulsa de nuevo **Brillo** para cerrar el panel. Los valores se recuerdan en ese PC.

Se usa la personalización HTML que ofrece Luna con su motor WebView. No se modifican sus archivos internos ni sus comprobaciones de integridad. Tampoco se captura la pantalla, se cambia la fuente o se reduce la opacidad de la ventana.

Para instalarlo en otro PC: cierra Luna y ejecuta `Instalar ajustes.ps1 -LunaDirectory "ruta de Luna"`. Se conserva el HTML personalizado anterior y se crea un respaldo dentro de `userconfig/respaldo-brillo-*`. Ese respaldo es privado y no debe compartirse: incluye la configuración anterior de Luna.

Para deshacerlo, con Luna cerrada restaura `extrahtml.html` y `config.json` desde ese respaldo. Si antes no había `extrahtml.html`, basta con desactivar la personalización HTML desde los ajustes de texto de Luna.

Es un ajuste local, no una función oficial de Luna Translator. Las actualizaciones o el borrado de los datos de WebView pueden restablecer el brillo.
