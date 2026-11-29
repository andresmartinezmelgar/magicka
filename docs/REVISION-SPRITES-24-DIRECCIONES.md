# Revisión de las regresiones de sprites de 24 direcciones

Revisión del 29 de noviembre de 2026. Base anterior: `285ad4e` (0.29.75).
Cambios revisados: hasta `ac7d028` (0.29.76), incluido `d68fc76`, donde se
introdujeron las 24 orientaciones. Los tres commits posteriores corresponden a
compatibilidad del servidor y comprobaciones de formularios.

## Hallazgos

| Prioridad | Ruta revisada | Problema y consecuencia |
|---|---|---|
| Alta | `WizardVisual.Update → WizardOutfitTexture.Get → WizardDirectionalAtlas.Bake` | Un cambio de aspecto generaba síncronamente 96 celdas, 2.457.600 píxeles, con deformación, muestreo bilineal y campo de distancias. Se ejecutaba en el hilo que dibuja la partida. |
| Alta | `WizardMotion` y selección de rumbo en `WizardVisual.Update` | Un fotograma sin desplazamiento interpolado seleccionaba `p.Facing`, aunque solo faltara una muestra de movimiento. La marcha y el apuntado podían alternar entre vistas vecinas. |
| Alta | `Main.Loading → Render → ActivateGame(prepared: true)` | Se dibujaba varias veces un mundo detenido y se conservaba ese reloj adelantado al entrar en la partida. Abrir un menú podía cambiar la fase del reloj al reanudar. |
| Media | `WizardSprites.Load` y retratos | Mostrar una vista de inventario, sala o bestiario podía provocar la generación completa del atlas de combate. |
| Media | Apariencias por instancia | Dos personajes o vistas con el mismo equipo podían repetir el cálculo y las asignaciones grandes; reconstruir una vista volvía a pagar ese coste. |
| Media | Fase de marcha | Cada fotograma sin desplazamiento reiniciaba los pasos, aunque el último movimiento confirmado siguiera activo. |

Los bloqueos síncronos y las transiciones descritas están presentes en el código
anterior. El modelo temporal reproduce la alternancia, pero no demuestra por sí
solo la causa de cada congelación observada en un dispositivo.

También se revisaron: reutilización de magos enemigos, muerte y reaparición,
interpolación de cámara, eventos de lanzamiento, vistas originales, UV del
sprite, auras de equipo, ojos míticos, shaders de enemigos especiales y
cancelación al volver al menú. No se modifican combate, Firebase ni protocolo.

## Correcciones

- `WizardAtlasJobs`: cola con un único trabajador CPU. Captura de recursos y
  publicación de texturas en el hilo del motor; cálculo sobre copias de datos
  propios fuera de ese hilo. No se espera a una tarea sin terminar y se publica
  como máximo una textura por fotograma.
- `WizardSprites`: fuentes separadas del atlas de combate. Mientras se prepara
  el fondo del menú se admite el atlas original con su cuadrícula correcta.
  La partida espera a tener las 24 direcciones y el equipo inicial preparados.
- `WizardOutfitCache`: una generación por aspecto compartido. Las vistas retienen
  el aspecto visible mientras esperan al nuevo. Textura, cuadrícula, tamaño de
  píxel, pies, ojos y punta del báculo cambian conjuntamente.
- La caché conserva las apariencias con usuarios y hasta dos apariencias sin
  usuarios. Una apariencia todavía en preparación se cancela al quedarse sin
  usuarios. Cerrar el cliente cancela las tareas sin esperar al trabajador ni
  permitir una publicación posterior contra recursos liberados.
- `WizardMotion`: el rumbo confirmado sigue disponible entre muestras. La fase
  del paso se conserva en los huecos breves y se detiene ante una parada
  confirmada o una ausencia prolongada de muestras, sin extrapolar posiciones.
- `ActivateGame`: restablece movimiento, orientación y tiempo de interpolación
  de jugadores y magos enemigos después de la carga; inicia destino y apuntado
  desde el personaje de la nueva partida.
- `sprites.generated` registra tiempo de captura, tiempo total y tiempo de subida
  para distinguir cálculo CPU de posibles costes nativos o de GPU.

El algoritmo de las imágenes mantiene sus 24 direcciones, las cuatro poses,
el agarre de cada arma y el cálculo de anclajes. El giro conserva velocidad
angular, recorrido corto e histéresis. Un equipo adquirido durante la partida
puede tardar en cambiar visualmente mientras se prepara; las estadísticas del
equipo se aplican con el estado del juego.

## Verificación realizada

- Revisión del diff completo y de los consumidores de `WizardSprites.Load`,
  de la carga, de la selección de fotogramas y de la liberación de recursos.
- Análisis sintáctico de todos los archivos C# modificados con Tree-sitter.
  Esto comprueba sintaxis; no sustituye al compilador ni verifica las API de Godot.
- `git diff --check`.
- Modelo temporal independiente con 20 combinaciones de 30/60/90/120/144 FPS,
  muestras a 20/60 Hz, llegada regular o con jitter, calentamiento de carga y
  pérdida breve de muestras. Reproduce alternancia en la lógica anterior y
  conserva la dirección de marcha con las correcciones. Otras 18 combinaciones
  comprueban la curva de posición, velocidad y fase de marcha. Es un modelo
  matemático, no una ejecución del cliente C# ni una medición de FPS del juego.

## Regresiones añadidas; ejecución pendiente

`--sprites-smoke` incorpora `CheckWizardCadences`, que ejecuta el cliente real
con las 20 combinaciones anteriores y comprueba marcha, parada, nueva vida y
apuntado. `CheckOutfitSwap` comprueba reutilización de apariencias, dos vistas
compartiendo textura, cambio de arma y origen de lanzamiento, conservación de
arte/anclajes mientras se genera otro aspecto y cancelación cuando deja de usarse.
Las pruebas existentes mantienen las 480 poses, colores, ojos míticos, estados
de control y las comprobaciones de posición sin extrapolación.

Al terminar la revisión inicial no se había compilado, ejecutado Godot,
exportado APK ni iniciado CI, conforme a `AGENTS.md`.

## Comprobaciones tras solicitar el tag de pruebas

La petición posterior del usuario autoriza la compilación y la publicación
preliminar. Se corrigió un `using Arcana.Core` omitido y se compiló el cliente
con el SDK 10.0.404. `--sprites-smoke` pasó con Godot 4.5.2 .NET, incluidas las
20 regresiones de cadencia, 480 poses, equipo compartido, lanzamiento y reaparición.
También pasaron `--equipment-smoke` y `--equipment-restore-smoke`: la preparación
asíncrona se espera antes de comprobar el cambio de textura y se conserva la
comprobación del sprite y la persistencia del equipo. Navegación utiliza el
plazo real de carga del protocolo en vez de un límite de fotogramas.

La publicación preliminar queda condicionada a las demás comprobaciones y los
empaquetados de CI. Su resultado está asociado al commit del tag en GitHub Actions.
La validación con el dispositivo afectado sigue pendiente.

La validación de dispositivo debe cubrir varias partidas consecutivas, equipo
mítico inicial y adquirido en combate, vueltas de 360°, abrir/cerrar menús,
congelación y quemadura, teletransporte/reaparición y hordas de supervivencia.
Los tiempos de captura y subida de los diagnósticos permitirán localizar un
coste restante de importación o GPU si todavía se producen pausas.

## Corrección de proporciones tras la prueba r719

La captura del usuario muestra una deformación de cara, barba y sombrero.
El generador anterior combinaba dibujos cardinales con proporciones distintas
mediante un warp de anclajes y mezcla de siluetas. Las comprobaciones de celdas
no vacías y distintas no detectaban esa pérdida de coherencia visual.

Se sustituye ese morph por una proyección de una única vista, con cabeza rígida,
columna del báculo rígida y un relieve pequeño en el torso. No se mezclan
orientaciones ni poses. El máximo desplazamiento es 5,542 píxeles fuente y el
jacobiano mínimo es 0,834; la transformación no puede plegar la figura.
Pies, ojos y lanzamiento se transforman con la misma función que los píxeles.

Se registran de nuevo los 80 anclajes de pies usando las botas modulares base
y la silueta principal de los otros magos. Se excluyen restos de la fila
siguiente bajo los pies de los PNG de especialidad. El equipo sigue
componiéndose antes de generar las orientaciones, incluidas las ocho familias
y mezclas de piezas. Se conservan la cola asíncrona, la caché compartida y las
correcciones de cadencia de r719.

La limitación es explícita: las 24 proyecciones parten de cuatro vistas, no de
24 dibujos nuevos. Ya no se intenta inventar una cara intermedia fundiendo dos
caras diferentes; en el límite de sector cambia el dibujo fuente.

### Validación de esta corrección

- Godot 4.7.2 estándar ejecutó un script GDScript independiente de remuestreo
  CPU con los PNG/WebP y metadatos reales: 480 celdas base, ocho conjuntos de
  familia y dos conjuntos combinados. Revisión visual del resumen, equipo y
  hojas de direcciones; las imágenes están en `SPRITES-MAGOS.md`.
- Modelo matemático independiente: 1.440 proyecciones de 15 apariencias,
  116.640 muestras de inversión, error máximo de 0,0000017 píxeles fuente.
  Comprueba cabeza y báculo rígidos y pies invariantes.
- Análisis sintáctico C# con Tree-sitter y `git diff --check`.
- `CheckWizardProjection`, añadido a `--sprites-smoke`, comprueba esas
  propiedades en el código real y utiliza una imagen sintética de colores
  incompatibles entre celdas para detectar mezclas de poses u orientaciones.

Esta revisión no compila el cliente ni genera APK, tags o releases, conforme
a `AGENTS.md`. Quedan pendientes la compilación, las regresiones C# y la
comprobación en el dispositivo. Las imágenes CPU no prueban FPS, shaders,
estados ni el resultado completo de una partida Android.
