# strike-zone-2d

Dos versiones del juego que comparten cuentas y amigos en Supabase:

- **Juego web** (`index.html`): se publica con GitHub Pages en https://elioravelobox-stack.github.io/strike-zone-2d/
- **JuegoAR** (`Assets/`, `Packages/`, `ProjectSettings/`): proyecto de Unity 6000.7.1f1 con AR Foundation y ARCore para Android. Se abre con Unity Hub > Add > esta carpeta.
  - Descargar para Android 8 o superior: https://github.com/elioravelobox-stack/strike-zone-2d/raw/apk/JuegoAR.apk
  - Compilar: menú **LightWars > Compilar APK**. Con ARCore detecta el suelo; en los demás teléfonos usa la cámara normal y el sensor de giro.
  - Cámara: si una forma de abrirla sale en negro prueba otra, también con la API antigua de Android (`Assets/Plugins/Android/CamaraClasica.java`), y recuerda la que funcionó en ese teléfono. Si la imagen llega oscura, compara una vez las dos maneras de abrirla, se queda con la que recoge más luz y aclara lo que falte (`Assets/Scripts/AR/Claridad.cs`); el botón **Brillo** la aclara más.
  - Salas de hasta 6 amigos, último en pie: la cámara reconoce a la persona y, con 3 jugadores o más, elige al rival vivo cuyo color de camiseta se parezca más. Por eso cada uno debe elegir el color que lleva puesto: si no, sus disparos se le cuentan al dueño de ese color. Quien parece un jugador ya eliminado solo pierde vida si se insiste en dispararle. El detector es YOLOX-nano (Apache 2.0) y corre en el teléfono; las imágenes no se envían. Para no marcar a quien no está, pide verlo claro o dos veces seguidas, descarta los recuadros que llenan toda la imagen y quita el nombre en cuanto la mira se aparta (`Assets/Scripts/Vision/PersonaEnMira.cs`).
  - Sin giroscopio, el giro se mide con el movimiento de la imagen de la cámara.
  - Armas: se ganan con logros (drones, partidas, eliminaciones y victorias) que lleva el servidor. Los modelos y los sonidos salen de obras de dominio público (créditos en `Assets/Modelos/Armas/LEEME.txt` y `Assets/Resources/Sonidos/LEEME.txt`); la música es original.
  - Pantallas: el juego se abre siempre de lado.
  - Personajes: ocho, que también se ganan con logros y se eligen aparte del arma (Jaguar, Kitsune, Minotauro, Anubis, Valquiria, Oni, Kraken y Parca). Están diseñados para el juego en `Assets/Editor/Operadores*.cs`; sus fotos y las de las armas, que se superponen, se crean con **LightWars > Preparar soldado**. El cuerpo de base y el bosque del menú son de dominio público (créditos en `Assets/Modelos/Soldado/LEEME.txt`).
  - Actualizaciones: la app consulta `version.json` en la rama `apk` y ofrece instalar la versión nueva con un botón. Lo publica `Herramientas/publicar.sh`. Google Play no permite que una app se actualice sola: antes de subirla allí hay que quitar `BotonActualizar` y `Assets/Plugins/Android/Actualizador.androidlib`.
  - Base de datos: ejecutar en orden los archivos de `supabase/`.
