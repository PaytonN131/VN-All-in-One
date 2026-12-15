# Brillo de Luna sin controles sobre el juego

**Opcional: solo si usas Luna Translator.** Desde Nitidez 4.8.5 abre **Luna > Preparar Luna**. La app detecta la instalación o permite elegir LunaTranslator.exe. Cierra Luna la primera vez y pulsa Preparar otra vez: crea un respaldo, instala la personalización y vuelve a abrir Luna. No necesitas ejecutar scripts.

Abre **Nitidez > Luna > Brillo manual de Luna**. Allí ajustas brillo, contraste y color, con los botones **Original**, **Suave** y **Noche**. El ajuste afecta tanto al texto como al recuadro de fondo. La caja de Luna no muestra botones ni menús, tampoco al grabar o tomar una captura.

El complemento usa la personalización HTML admitida por Luna con su motor WebView. No cambia archivos internos ni verificaciones de integridad. Conserva el color y la transparencia del fondo, que ahora se dibuja dentro de esa personalización para poder ajustar su brillo.

El script `Instalar ajustes.ps1 -LunaDirectory "ruta de Luna"` se conserva como alternativa manual para versiones anteriores. En 4.8.5 se recomienda el botón de la app. Los respaldos se guardan en `userconfig/respaldo-brillo-*`: son privados y no deben compartirse. No publiques tus configuraciones de Luna.

Para deshacerlo, con Luna cerrada restaura `extrahtml.html`, `config.json` y `ui_settings.json` desde el respaldo. Si antes no había HTML personalizado, desactívalo desde los ajustes de texto de Luna.

Es una personalización local, no una función oficial de Luna Translator. Los controles se comunican con ella mediante un pequeño archivo local; no se abre ningún servidor ni se usa Internet.
