# Corrección de Luna en 4.8.1

Comprobaciones del 12 de diciembre de 2026, exclusivamente con ventanas sintéticas; Dota 2 queda fuera de las pruebas.

En 4.8.0, cambiar la lista o el orden de las ventanas de Luna destruía todas sus sesiones de captura. Además, un cambio de tamaño invalidaba su imagen y la interfaz podía mostrar brevemente la caja original sin atenuar.

La corrección reutiliza las sesiones por ventana, conserva durante el cambio de tamaño la última imagen atenuada y espera al tamaño correcto para guardar una foto. Las ventanas ausentes pueden conservar su sesión durante diez segundos; al apagar la función se liberan inmediatamente. Hay un máximo de ocho sesiones por capturador. Un error de una capa no obliga a reiniciar las demás.

Resultados:

- 60 cambios de lista, orden y presencia sin crear sesiones adicionales.
- 90 muestras de una caja con altura alternante sin perder su imagen atenuada.
- Capturas PNG, traducción animada en MP4 de 60 fotogramas, transparencia, brillo independiente y recorte al área del juego correctos.
- Exclusión de ventanas protegidas y liberación de sesiones al desactivar comprobadas.
- Ocho paneles, atajos y persistencia comprobados.

Se ensayó PrintWindow con la Luna real, pero devolvió un fondo negro opaco. Se descartó esa alternativa para no estropear la transparencia del texto.

No se oculta ni se altera el indicador de captura de Windows. La [API oficial para solicitar captura sin borde](https://learn.microsoft.com/en-us/uwp/api/windows.graphics.capture.graphicscapturesession.isborderrequired) requiere Windows build 20348 o posterior y autorización del sistema; este PC usa build 19045. Puede seguir viéndose el indicador fijo. Falta confirmar visualmente el resultado al avanzar diálogos en la novela real con la versión instalada.
