# strike-zone-2d

Dos versiones del juego que comparten cuentas y amigos en Supabase:

- **Juego web** (`index.html`): se publica con GitHub Pages en https://elioravelobox-stack.github.io/strike-zone-2d/
- **JuegoAR** (`Assets/`, `Packages/`, `ProjectSettings/`): proyecto de Unity 6000.7.1f1 con AR Foundation y ARCore para Android. Se abre con Unity Hub > Add > esta carpeta.
  - Descargar para Android 8 o superior: https://github.com/elioravelobox-stack/strike-zone-2d/raw/apk/JuegoAR.apk
  - Compilar: menú **LightWars > Compilar APK**. Con ARCore detecta el suelo; en los demás teléfonos usa la cámara normal y el sensor de giro.
  - Salas de hasta 6 amigos, último en pie: la cámara reconoce a la persona y el color de su camiseta. El detector es YOLOX-nano (Apache 2.0) y corre en el teléfono; las imágenes no se envían.
  - Sin giroscopio, el giro se mide con el movimiento de la imagen de la cámara.
  - Armas: se ganan con logros (drones, partidas, eliminaciones y victorias) que lleva el servidor. Sus sonidos y la música son originales, creados con los programas de `Herramientas/`.
  - Base de datos: ejecutar en orden los archivos de `supabase/`.
