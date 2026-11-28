# VN-All-in-One

**Nitidez VN 4.7.0**

Ajusta la imagen de tus novelas visuales, guarda sus voces y captura tus escenas favoritas.

[Ver versiones publicadas](https://github.com/PaytonN131/VN-All-in-One/releases)

![Nitidez VN](docs/inicio.png)

## Cómo usarlo

Extrae toda la carpeta del paquete y abre **NitidezVN.exe**. Abre tu novela en ventana o sin bordes, selecciónala en **Inicio** y pulsa **Conectar juego**.

- **Imagen:** elige un estilo, ajusta nitidez y color, y conserva tus ajustes con **Guardar mi estilo**. Hay cinco opciones nuevas: Frío suave, Lectura descansada, Sombras claras, Cine tenue y Sin ajustes. El botón **+** enciende o apaga el filtro.
- **Audio:** después de escuchar una frase, pulsa la tecla de audio para conservar los últimos segundos. Abre **Editar clips** para elegir el tramo y guardarlo como MP3.
- **Clips:** empieza y detén la grabación con tus teclas. Se guarda con el filtro aplicado. Después aparece **Editar último clip**, sin tener que buscarlo; **Abrir otro MP4** permite elegir uno anterior. El editor no se abre solo ni te saca de la partida.
- **Capturas:** guarda una imagen nueva de la novela, con tus ajustes de imagen.
- **Teclas:** elige tus propias teclas o combinaciones.

Atajos iniciales: **.** para audio, **{** para empezar un clip, **}** para terminarlo y **<** para una captura. Funcionan con la novela al frente. **Ctrl + Alt + F8** alterna el filtro y **Ctrl + Alt + F10** cierra el programa.

## Editar audio y clips

El editor de clips abre con una vista previa grande a la izquierda y los controles a la derecha. La vista previa se adapta al panel manteniendo la proporción; esto no cambia la resolución del archivo. En audio se mantiene la onda con las marcas de recorte.

1. **Elige y revisa.** Selecciona el audio o abre el último clip. En vídeo, **▶** continúa desde el cursor y pasa a **Pausar** mientras reproduce. **Al inicio** vuelve al comienzo del tramo; **Ver final** reproduce solo sus últimos tres segundos. Puedes activar **Repetir selección**.
2. **Ajusta el tramo.** Cambia el inicio y el final. En audio puedes arrastrar las marcas de la onda; en clips puedes marcar la posición que estás viendo.
3. **Ponle nombre y guarda.** Escribe el nombre en el panel de la derecha y pulsa Guardar. El MP3 se guarda directamente. En vídeo, **Guardar cambios · reemplazar clip** deja un único MP4 con el nombre elegido: sustituye el clip abierto por el tramo seleccionado. Si solo cambias el nombre, no se recodifica. Si el nombre pertenece a otro clip, te pide elegir uno distinto.

Los botones para descartar audio o enviar un clip a la Papelera están separados de Guardar. **Abrir carpeta** te lleva directamente a tus archivos.

El recorte se prepara primero en un archivo temporal. El anterior se sustituye solo cuando la exportación termina correctamente; un fallo de guardado conserva el archivo previo. Después de guardar, el cursor mantiene su posición dentro del nuevo tramo. El recorte reemplaza el contenido anterior: cierra sin guardar si quieres conservarlo entero. La vista previa se adapta al panel sin cambiar la resolución del MP4.

## Sonidos de confirmación

Capturas, audio y clips tienen un tono breve de inicio y dos tonos ascendentes al completarse. Un aviso grave indica un fallo. En vídeo, la confirmación final llega cuando el archivo está guardado. Se reproducen en segundo plano y puedes desactivarlos en **Teclas → Confirmaciones**. Si no los escuchas, revisa el volumen de Nitidez en el mezclador de Windows; la app no cambia tu volumen.

## Grabación

En **Clips → Tamaño del clip**, deja **Del juego — automática** para grabar al tamaño actual de la imagen de la novela. El programa muestra sus dimensiones y conserva el filtro, sin forzar la imagen a 1080p ni estirarla. Por ejemplo, si el área del juego mide **1280×720**, el clip también medirá **1280×720**, aunque el monitor use otra resolución.

Las opciones 1080p y 720p siguen disponibles si quieres reducir el trabajo del equipo. Para conservar el tamaño del juego, usa la opción automática. Una resolución mayor necesita más recursos y puede producir archivos más grandes.

Cada clip mantiene el tamaño con el que empezó. Si cambias la resolución del juego mientras grabas, el clip se guarda y aparece un aviso: inicia otro para usar el nuevo tamaño. Así se evita deformar la imagen.

La captura ya está preparada cuando pulsas: conserva los fotogramas mientras el archivo empieza a escribirse, sin descartar un segundo al principio.

Los clips nuevos usan un ajuste de calidad más alto para conservar mejor las letras, las líneas finas y el detalle. El filtro sigue aplicado y se conserva la resolución del juego. Usa **60 FPS** para escenas con movimiento. No se impone un límite de MB: el peso depende de la escena y la duración.

La mejora se aplica a las grabaciones nuevas. No puede recuperar detalle que ya se perdió en un archivo anterior. Si amplías un clip de 1280×720 a pantalla completa, se verá más grande, pero seguirá teniendo los mismos píxeles.

## Tus archivos

Se guardan en **D:\Archivos VN All in One**, separados en **Capturas**, **Grabaciones** y **Clips**, con una subcarpeta por juego. Si no tienes unidad D:, se usa Documentos. Las carpetas se crean solas.

En **Inicio** puedes corregir el nombre del juego. Las capturas llevan nombres como **Wagamama_01.png**. Si un nombre de audio o recorte ya existe al guardar, se añade un número para conservar ambos.

Al actualizar, **Videos pasa a llamarse Clips**. Se conservan los archivos y las subcarpetas de cada juego. Si Clips ya existe, se unen las carpetas sin reemplazar archivos con el mismo nombre. Cierra la versión anterior y los reproductores antes de actualizar para que Windows permita el cambio.

El cursor de Windows queda fuera de las capturas y los clips; uno dibujado dentro del propio juego puede aparecer.

## Antes de empezar

Para Windows 10 22H2 o Windows 11. Grabar clips requiere una NVIDIA compatible. Para guardar audio y clips necesitas FFmpeg; si falta, abre **Preparar FFmpeg.cmd** y sigue sus pasos. El filtro y los PNG funcionan sin él.

La grabación está limitada a 30 minutos por clip y se detiene si queda poco espacio. La fluidez y el tiempo de respuesta dependen del juego y del equipo. Usa ventana o sin bordes; la pantalla completa exclusiva puede impedir que se vea el filtro.


## Identificación de esta versión

En **Acerca de** puedes consultar la versión, el autor PaytonN131 y el proyecto. Los paquetes nuevos incluyen una lista para comprobar que los archivos no cambiaron. Esta comprobación no sustituye al antivirus ni garantiza que no aparezcan alertas. No desactives la protección de Windows ni añadas excepciones para abrir el programa.
