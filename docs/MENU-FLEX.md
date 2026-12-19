# Menús de Arcana Arena

## Navegación

Inicio ofrece **Jugar online**, **Contra la IA**, **Supervivencia** y **Mi perfil**. Contra la IA inicia una partida en el dispositivo con selección de modo, mapa y bots; no requiere el directorio del servidor ni una cuenta Google. Las demás entradas de juego usan el directorio del servidor. Supervivencia preselecciona la creación de una sala de oleadas. La ayuda sigue en la barra inferior.

- En el editor táctil, arrastra un control hacia el centro de otro para alinear una columna o fila. Las guías desaparecen al soltar. Se conservan 8 píxeles de margen y 48 entre el borde de la pantalla y los joysticks. La adaptación de la imagen al recuperar el foco conserva las posiciones guardadas.
- Al acabar, **Botín de la partida** permite consultar cada pieza y sus mejoras. El inventario permanente incluye exclusivamente entregas verificadas de esa serie o de sus hitos de Supervivencia.

- En Mi perfil, Ajustes agrupa sonido, partículas y controles táctiles.
- En Inventario, las acciones de venta, equipar y mejorar se muestran en una fila con sus costes, y la rejilla no reserva columnas para objetos inexistentes. La estrella protege una pieza. Detalles despliega sus atributos y la comparación. Opciones agrupa la venta automática por ranura. Solo afecta al botín nuevo de calidad inferior al límite.
- En Supervivencia, Partida contiene la guía. Equipo da acceso a la configuración automática desde Opciones. Estadísticas incluye Mi daño. Bots aliados aparece al jugar con aliados IA.
- En los submenús de Supervivencia, Atrás vuelve un nivel y Continuar cierra el menú. En cooperativo, el combate sigue activo.

## Recorrido anterior

### Ambientación y partículas

El [vídeo del recorrido](images/ambiente/Arcana-Arena.mp4) muestra nueve pantallas. Los PNG se guardaron directamente desde el viewport de Godot 4.5.2 .NET a 1280 × 720, en Linux con la interfaz móvil y una sesión de invitado. El cliente utilizó los ensamblados C# de `preview-v0.29.76-r721` y las escenas y scripts nuevos de esta rama. El APK de ese tag conserva la interfaz anterior.

| Pantallas | Capturas del cliente |
| --- | --- |
| Selección de partida | [Inicio](images/ambiente/01-inicio.png) · [Configuración PvP](images/ambiente/03-pvp.png) |
| Cuenta | [Mi perfil](images/ambiente/04-perfil.png) · [Controles táctiles](images/ambiente/05-controles.png) · [Bestiario](images/ambiente/06-bestiario.png) |
| Navegación inferior | [Ayuda](images/ambiente/07-ayuda.png) · [Tienda](images/ambiente/08-tienda.png) · [Inventario](images/ambiente/09-inventario.png) |

[MenuArt.gd](../src/Arcana.Client/Menus/MenuArt.gd) comparte el cielo de Inicio, los sellos elementales y los magos. [MenuInterior.gd](../src/Arcana.Client/Menus/MenuInterior.gd) da estilo a los formularios y a las tarjetas que aparecen al navegar. Las salas, las estadísticas y el resto de secciones usan el mismo marco. [MenuOverlays.gd](../src/Arcana.Client/Menus/MenuOverlays.gd) aplica el estilo a una lista de paneles concretos, entre ellos la pausa, la sala de espera y la pantalla de carga. El editor de posiciones muestra los [controles y el HUD de partida](HUD-ARCANO.md).

[SpellDust.gd](../src/Arcana.Client/Menus/SpellDust.gd) anima el polvo detrás del contenido y las estelas sobre los bordes dorados. Cada pulsación activa un destello de 0,62 segundos. Solo se anima el menú visible en primer plano, con un máximo de tres destellos simultáneos. Los efectos se detienen al ocultar el menú o perder el foco de la aplicación.

### Repetir el recorrido

El [script de capturas](../scripts/capture-menu-tour.gd) necesita el cliente .NET ya compilado e importado y una pantalla disponible. En Linux se puede aislar la sesión de invitado en un directorio temporal. Desde la raíz del proyecto, con `GODOT` apuntando al ejecutable .NET, ejecuta

```bash
export CAPTURE_DIR="$PWD/artifacts/recorrido"
XDG_DATA_HOME="$(mktemp -d)" RECORD_MENUS=yes "$GODOT" \
  --path "$PWD/src/Arcana.Client" --fixed-fps 20 --disable-vsync --audio-driver Dummy \
  --script "$PWD/scripts/capture-menu-tour.gd" -- --preview-menu --mobile
ffmpeg -framerate 20 -i "$CAPTURE_DIR/motion/%05d.png" -c:v libx264 -preset fast \
  -crf 18 -pix_fmt yuv420p -movflags +faststart -threads 3 -an "$CAPTURE_DIR/Arcana-Arena.mp4"
```

El recorrido combina pulsaciones con accesos directos del cliente para abrir la configuración PvP, los ajustes y el bestiario. El vídeo reúne 354 fotogramas en 17,7 segundos y omite las esperas de navegación. La tienda y el inventario muestran lo que permite la sesión de invitado. Las capturas no miden el rendimiento en Android.

Para comprobar la integridad del vídeo y de los nueve PNG publicados, ejecuta

```bash
(cd docs/images/ambiente && sha256sum -c SHA256SUMS.txt)
```

## Diseño adaptable

[Home.tscn](../src/Arcana.Client/Menus/Home.tscn) distribuye el título y las tarjetas con los contenedores nativos de Godot. Las cuatro tarjetas ocupan dos filas en tamaños intermedios o una fila en pantalla panorámica suficientemente ancha. Con menos de 555 píxeles se usa una columna. El acceso contra IA permanece visible cuando las partidas online están deshabilitadas.

Las ilustraciones utilizan los magos y los círculos mágicos del juego. Mi perfil muestra el mago seleccionado. Los títulos usan Cormorant Garamond, con su [licencia OFL](../src/Arcana.Client/Menus/Art/OFL.txt).

[MenuFrame.tscn](../src/Arcana.Client/Menus/MenuFrame.tscn) contiene la cabecera y la navegación inferior que comparten los menús. [ArcanaMenuChrome.cs](../src/Arcana.Client/Scripts/ArcanaMenuChrome.cs) conecta este marco con el cliente. Las pantallas interiores conservan su propio contenido.

## Reproducir la prueba

Desde la raíz del repositorio en Linux, con Godot 4.5.2 en el PATH y una pantalla disponible, ejecuta

```bash
bash scripts/check-flex-menu.sh
```

Para elegir el ejecutable y usar una pantalla virtual, ejecuta

```bash
GODOT=/ruta/al/ejecutable/de/Godot xvfb-run -a bash scripts/check-flex-menu.sh artifacts/menu
```

El [script](../scripts/check-flex-menu.sh) copia las escenas, los recursos y los ajustes de pantalla del cliente a un proyecto temporal. La [prueba](../scripts/check-flex-menu.gd) comprueba los límites de los botones, el espacio para los textos, los solapamientos, los cambios de modo y las señales de pulsación. También verifica la posición y duración de los destellos, su límite y la suspensión de las partículas al cubrir u ocultar el menú. Guarda las imágenes en `artifacts/menu` por defecto.

La ejecución de referencia terminó con `MENU_OK 12 tamaños, 4 combinaciones de modos, 102 pulsaciones`. La comprobación se ejecutó en Linux sin ventana. La prueba aísla la interfaz y deja fuera la compilación del cliente C#, la conexión a servicios, el inicio de partidas y las pruebas en dispositivos Android.

Las [sumas SHA-256](images/menu/SHA256SUMS.txt) permiten comprobar la integridad de los PNG publicados. Una ejecución en otra GPU o con otra versión del motor puede producir diferencias en los píxeles.

```bash
(cd docs/images/menu && sha256sum -c SHA256SUMS.txt)
```
