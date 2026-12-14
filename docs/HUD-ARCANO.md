# Interfaz de partida de Arcana Arena

[Ver los controles en movimiento](images/combate/Arcana-Combate.mp4) · [Volver a los menús](MENU-FLEX.md) · [Objetos y niveles](EQUIPO-VISUAL.md)

![Partida de Supervivencia con Agua, Frío y Tierra preparados](images/combate/01-supervivencia.png)

## Durante el combate

La vida deja un rastro breve al recibir daño. Con un 25 % de vida o menos, el marco y los laterales pulsan en rojo. Los destellos verdes indican curación y los azules, un aumento del escudo. La energía sigue en violeta.

Las palancas siguen la posición efectiva de los dedos. Al tocar un elemento se ilumina su gema. Los tres huecos respetan el orden de selección y forman un círculo de invocación mientras se prepara el hechizo. En Supervivencia, tres piezas de equipo flanquean el reloj por cada lado. Los bordes conservan la calidad del objeto y las piezas míticas tienen dos luces en movimiento. La brújula ocupa el marco del minimapa cuando el modo lo muestra.

La clasificación táctil oculta los mandos y el resumen de Supervivencia mientras está abierta. Al cerrarla se recuperan los controles. Los gestos, tamaños y posiciones se mantienen en el editor táctil. El reloj, los indicadores de mejora, la reaparición y los resultados se alimentan de los valores del cliente. El código de presentación está en [Menus/Combat](../src/Arcana.Client/Menus/Combat).

## Partículas de la interfaz

El selector está en **Mi perfil** y en **Pausa**, junto a los ajustes de sonido. Se guarda localmente en `user://arcana-visual.cfg` y se comparte con los menús.

| Ajuste | Efecto |
| --- | --- |
| Automáticas | Reduce la cantidad si se baja de 45 FPS o hay al menos 12 enemigos visibles en Supervivencia. Mantiene la reducción 0,75 s tras detectar una oleada. |
| Altas | Hasta cinco destellos simultáneos por capa de combate, con diez partículas en cada uno. |
| Reducidas | Hasta dos destellos de cinco partículas por capa y menos polvo en los menús. |
| Desactivadas | Oculta las partículas. Conserva la lectura de las barras, el aviso de vida crítica y la cuenta atrás. |

## Capturas verificables

| Partida local | Vistas del cliente |
| --- | --- |
| Combate | [Supervivencia](images/combate/01-supervivencia.png) · [Duelo](images/combate/08-duelo.png) |
| Clasificación | [1280 × 720](images/combate/02-clasificacion.png) · [640 × 450](images/combate/09-tabla-compacta.png) · [Daño personal](images/combate/03-estadisticas.png) |
| Supervivencia | [Tienda](images/combate/04-tienda.png) · [Poderes](images/combate/05-poderes.png) · [Pausa](images/combate/06-pausa.png) · [Reliquias](images/combate/07-reliquias.png) |

Las vistas de [victoria](images/combate/10-victoria.png), [derrota](images/combate/11-derrota.png) y [poder mejorado](images/combate/12-mejora.png) corresponden a escenarios de prueba del cliente con resultados, recompensas pendientes y oro simulados. Las dos primeras usan `--mobile-menu-smoke` y la última usa `--defense-smoke`.

Los PNG proceden directamente del viewport de Godot 4.5.2 .NET en Linux con la interfaz móvil. El vídeo contiene 109 fotogramas de una partida local a 20 fotogramas por segundo de simulación. El contador visible corresponde al entorno de captura con renderizado por software. El recorrido utiliza los ensamblados C# existentes de `preview-v0.29.76-r721` y los scripts de interfaz de esta rama. El APK de ese tag es anterior a estos cambios.

## Repetir la verificación

El [recorrido](../scripts/check-battle-ui.gd) necesita el cliente .NET ya compilado e importado. Desde la raíz del repositorio en Linux, con la variable `GODOT` apuntando al ejecutable .NET y una pantalla disponible, se puede usar un perfil temporal.

```bash
export CAPTURE_DIR="$(mktemp -d)"
XDG_DATA_HOME="$(mktemp -d)" RECORD_HUD=yes "$GODOT" \
  --path "$PWD/src/Arcana.Client" --fixed-fps 20 --disable-vsync --audio-driver Dummy \
  --script "$PWD/scripts/check-battle-ui.gd" -- --preview-menu --mobile
ffmpeg -framerate 20 -i "$CAPTURE_DIR/motion/%05d.png" -c:v libx264 -preset fast \
  -crf 20 -pix_fmt yuv420p -movflags +faststart -threads 3 -an "$CAPTURE_DIR/Arcana-Combate.mp4"
```

El recorrido comprueba las entradas y la clasificación en dos tamaños. También prueba los límites de partículas y la configuración local. Después de guardar las vistas de Supervivencia, modifica temporalmente los valores de las barras para comprobar los avisos y los restablece antes de salir. Con `--headless` se ejecutan las comprobaciones sin generar imágenes.
