# Inicio de Arcana Arena

![Menú principal con los dos modos y el tutorial disponibles](images/menu/Arcana-Arena-1440x900.png)

## Capturas originales

Godot 4.5.2 .NET guardó estos PNG directamente desde el viewport durante la [prueba del menú en GitHub Actions](https://github.com/andresmartinezmelgar/magicka/actions/runs/49098574029). Se usó un invitado de prueba con el primer mago del juego. La prueba cambia la disponibilidad de los modos en memoria y deja intacta la configuración del servidor.

| Resolución | Estado de Inicio |
| --- | --- |
| [1440 × 900](images/menu/Arcana-Arena-1440x900.png) | PvP, IA y tutorial disponibles |
| [1600 × 720](images/menu/Arcana-Arena-1600x720.png) | El mismo menú en formato panorámico |
| [640 × 450](images/menu/Arcana-Arena-640x450.png) | Vista compacta con etiquetas abreviadas |
| [1280 × 720](images/menu/Arcana-Arena-1280x720-local.png) | Solo juego local, con el tutorial oculto |

## Diseño adaptable

[Home.tscn](../src/Arcana.Client/Menus/Home.tscn) distribuye el espacio entre el título, las tarjetas y el tutorial con los contenedores nativos de Godot. Las cuatro tarjetas forman una cuadrícula de 2 × 2. Cuando solo hay un modo de juego y el ancho disponible alcanza 640 píxeles, las tres opciones ocupan una fila. Por debajo de 555 píxeles se usa una columna.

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

El [script](../scripts/check-flex-menu.sh) copia las escenas, los recursos y los ajustes de pantalla del cliente a un proyecto temporal. La [prueba](../scripts/check-flex-menu.gd) comprueba los límites de los botones, el espacio para los textos, los solapamientos, los cambios de modo y las señales de pulsación. Guarda las imágenes en `artifacts/menu` por defecto.

La ejecución de referencia terminó con `MENU_OK 12 tamaños, 4 combinaciones de modos, 126 pulsaciones`. Se ejecutó en Linux con Mesa y Xvfb. La prueba aísla la interfaz y deja fuera la compilación del cliente C#, la conexión a servicios, el inicio de partidas y las pruebas en dispositivos Android.

Las [sumas SHA-256](images/menu/SHA256SUMS.txt) permiten comprobar la integridad de los PNG publicados. Una ejecución en otra GPU o con otra versión del motor puede producir diferencias en los píxeles.

```bash
(cd docs/images/menu && sha256sum -c SHA256SUMS.txt)
```
