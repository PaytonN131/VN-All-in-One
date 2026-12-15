# Historial de versiones

## 4.8.5 — Preparar Luna desde Nitidez

- Añade Preparar Luna y selección de LunaTranslator.exe desde la app, con detección de la carpeta y respaldo de los ajustes antes de instalar la personalización.
- Configura brillo, contraste y color del texto y del fondo sin ejecutar scripts aparte.
- Añade luces verdes y rojas para juego, Luna, preparación del brillo y FFmpeg, con una explicación de cada estado.
- Marca Luna como opcional: no usarla no bloquea las otras funciones.
- Incluye la corrección de grabación y las dependencias del paquete completo 4.8.4.

## 4.8.4 — Grabación compatible y paquete completo

- Corrige thread_queue_size para que se aplique a la salida y funcione con FFmpeg reciente.
- Incluye FFmpeg Full 9.1 y FFprobe en un instalador por usuario, sin descargas adicionales al instalar.
## 4.8.3 — Luna sin controles sobre la novela

- Mueve los ajustes de brillo, contraste y color de Luna al panel de Nitidez, para que no aparezcan sobre el juego ni en capturas y clips.
- Aplica el ajuste manual también al recuadro de fondo de Luna, conservando su color y transparencia.
- Mantiene la opción de incluir o excluir la traducción en capturas y clips.
- Incluye la personalización de Luna, sus instrucciones y el instalador con respaldo para usarla en otro PC.
- Publica el paquete de Windows en RAR y ZIP, el código fuente y sus huellas SHA-256.

## 4.8.2 — Ajustes manuales de lectura para Luna

- Sustituye la adaptación automática de brillo durante la partida por controles manuales de brillo, contraste y color.
- Añade los perfiles Original, Suave y Noche.

## 4.8.1 — Continuidad de la captura de Luna

- Conserva las sesiones de captura y los fotogramas atenuados durante cambios de diálogo.

## 4.8.0 — Traducción en capturas y clips

- Añade la opción de incluir Luna Translator en capturas y clips.

## 4.7.0 — Confirmaciones y edición de un único clip

- Añade avisos breves de inicio, final y error para capturas, audio y clips, con opción de desactivarlos. La reproducción se procesa fuera del hilo de captura.
- Permite abrir el último clip directamente al terminar, sin un selector de archivos ni abrir un editor sobre la partida automáticamente.
- ▶ continúa desde el cursor; incorpora pausa, repetición de selección, revisión de los últimos tres segundos y pasos de 0,1 s.
- Guardar reemplaza el clip por el tramo elegido y permite cambiar su nombre; no deja una segunda copia final. Un cambio solo de nombre no recodifica. Colisiones y fallos conservan los datos previos.
- Consulta la duración precisa con FFprobe para evitar perder fracciones de segundo en la línea de tiempo.
- Añade cinco estilos de imagen y permite guardar y recuperar un estilo personal sin nuevos efectos de procesamiento.


## 4.6.1 — Identificación y distribución verificable

- Añade Acerca de con versión, autor y enlace al proyecto, y completa los datos del ejecutable y la biblioteca.
- Genera compilaciones reproducibles con las mismas herramientas y entradas; registra sus huellas y compiladores.
- Crea paquetes limpios mediante una lista explícita, con verificación SHA-256 y huella del ZIP.
- Limita FFmpeg y FFprobe a archivos y canales locales; conserva filtros, audio, capturas y clips.
- Documenta las dependencias y las detecciones pendientes sin afirmar una certificación de seguridad ni eliminar protecciones.


## 4.6 — Más detalle, vista previa grande y carpeta Clips

### Grabación
- Sustituye el presupuesto fijo de compresión por un perfil H.264 de calidad alta para conservar mejor textos, bordes y líneas finas.
- Aplica el mismo perfil a los recortes y mantiene la resolución y los FPS de la fuente.
- Define la conversión y la información de color BT.709 de forma consistente.
- Mantiene el inicio de captura preparado, el filtro aplicado, MP4 compatible y la ausencia de límite de tamaño.

### Editor
- Amplía la ventana y permite que la vista previa ocupe la mayor parte del editor de clips.
- Coloca recorte, nombre y guardado en una barra lateral.
- Evita ampliar la imagen por encima de su tamaño original cuando cabe y elimina el límite de 540p de las vistas previas alternativas.

### Archivos
- Renombra Videos a Clips conservando juegos, nombres y contenido.
- Si el destino ya existe, une sin sobrescribir; los nombres repetidos reciben un número.
- Actualiza las rutas para grabar, abrir carpetas, recortar, renombrar y enviar archivos a la Papelera.

Verificaciones: comparación controlada de texto y líneas frente al perfil anterior; grabación a tamaños pares e impares, con filtro y a 60 FPS; reproducción y guardado en el editor ampliado; migración repetible con protección de conflictos. En este PC se renombró la carpeta real y se verificaron sus seis archivos con SHA-256, sin cambios de contenido.
