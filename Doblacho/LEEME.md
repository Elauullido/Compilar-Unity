# Doblacho

## Descargar
Cada cambio en la rama `juego-doblacho` se compila solo (Actions > Compilar Doblacho).
Al terminar aparece en **Releases** como `Doblacho N`, con el .apk, el .zip de Windows (descomprimir y abrir juego.exe o Doblacho.exe) y el proyecto.
No hay versión web: Unity no permite micrófono en WebGL.

## Arte
El logo, el icono y la portada son propios: `python3 herramientas/arte.py`. Las capturas de cada compilación quedan en la rama `capturas-doblacho`.
Al actualizar en Android puede pedir desinstalar la versión anterior (se borran tus paquetes: compártelos antes).

## Videos y paquetes
### Lo más fácil: un .zip con tus videos
- Videos .mp4 (o .webm/.mov), sin carpetas dentro del zip.
- Opcional: un .srt por video con el mismo nombre (`escena.mp4` y `escena.srt`). Queda listo solo.
- En el .srt, si escribes `Nombre: texto`, ese es el personaje. Sin nombres se alternan dos voces.
- Un video largo se parte en escenas de hasta 8 líneas.
- Sin .srt: al importar, el juego lee el audio en segundo plano (sin reproducir el video), separa las voces y cuenta las líneas de cada una. En Mis videos > Revisar voces puedes corregir la cantidad de voces, cambiar quién dice cada línea y escribir el texto. La separación es aproximada y falla más con música de fondo.
- El juego no trae escenas: se juega con tus videos.
- Paquetes y videos > Nueva escena con video: elige un mp4, marca Inicio y Fin de cada línea, asigna personaje y guarda.
- "Compartir .zip" crea el paquete. Tus amigos usan "Importar paquete .zip".
- Un paquete es un zip con pack.json y los videos, sin carpetas.

## En línea
- La sala usa un servidor MQTT público gratuito, con los mensajes cifrados a partir del código de sala.
  No tiene garantías: si falla, crea otra sala. Quien tenga el código puede entrar.
- Usa audífonos para el chat de voz.

## Video guardado
Es un .avi (MJPEG). En celular ábrelo con VLC.
