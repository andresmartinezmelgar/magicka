# Sprites de los magos

Primera pasada de arte para los personajes, integrada en la arena de v0.5.0. Los cinco magos sustituyen los cuerpos hechos con cilindros y conos. Tienen túnica, rostro, barba, sombrero, botas, bastón y una pose de lanzamiento propia de la especialidad.

| Tipo | Detalles de especialidad | Archivo en `src/Arcana.Client/Assets/Wizards/` |
|---|---|---|
| Equilibrado | Sombrero flexible, barba blanca, runas y cristal ámbar | `balanced.png` |
| Piromante | Sombrero naranja, barba cobriza, ribetes de llamas | `pyromancer.png` |
| Criomante | Sombrero blanco con cristales, hombros de piel, copos | `cryomancer.png` |
| Tempestario | Sombrero violeta con puntas, capa y runas de rayo | `stormcaller.png` |
| Geomante | Sombrero ocre, hombreras de piedra, runas geométricas | `geomancer.png` |

![Los cinco magos en ambos equipos](images/wizards.png)

## Formato y animación

### Giro de 24 orientaciones

El cliente genera **24 vistas por mago**, separadas 15°, con cuatro poses por vista:
96 celdas por personaje y 480 entre los cinco magos. El atlas de combate tiene
1280 × 1920 píxeles, en una cuadrícula de 8 × 12. Un trabajador CPU genera las
vistas fuera del hilo de dibujo; girar solo selecciona una celda. La carga espera
a los cinco magos y al equipo inicial antes de activar la partida.

`WizardDirectionalAtlas.cs` conserva los 24 pasos de orientación y usa una sola
de las cuatro vistas originales en cada paso. El relieve horizontal está
limitado a 5,55 píxeles del original (2,46 en la celda de combate). Sombrero,
rostro y barba se desplazan como una pieza rígida; el báculo conserva su rectitud
y los pies permanecen anclados. No se mezclan dos caras ni se deforma su silueta
para hacerla coincidir con otro dibujo. El filtrado bilineal premultiplicado
solo lee vecinos de la misma pose y orientación.

Son proyecciones conservadoras de cuatro dibujos, **no 24 vistas redibujadas**:
al cruzar entre sectores cambia la vista fuente. El controlador mantiene sus
pasos de 15°, la velocidad angular y la histéresis. Esta corrección prioriza
conservar las proporciones del arte y elimina el morph que estiraba las caras.

Con al menos una pieza visible, las cinco clases usan la plantilla articulada
del Equilibrado antes de generar sus orientaciones. La barba y las piezas
libres conservan la afinidad de clase. Al retirar las cuatro piezas, el cliente
recupera el atlas original de la clase. Los ojos y el lanzamiento siguen los
anclajes de la plantilla activa. Las vistas equipadas se pueden revisar en la
[galería de equipo](EQUIPO-VISUAL.md).

`WizardFacing.cs` sigue el arco más corto, con velocidad angular independiente de
los FPS y un margen de dos grados contra el ruido en los límites de cada vista.
La marcha sigue el desplazamiento y el lanzamiento sigue el apuntado. La
congelación y el aturdimiento bloquean el giro visual; reaparecer o reutilizar
un enemigo restablece su orientación. El apuntado y el daño del servidor no
cambian.

Inventario, sala de espera y bestiario conservan el atlas fuente y la resolución
original, sin generar las vistas de combate. Los personajes comparten texturas
por apariencia, también con equipo personalizado. Durante un cambio de equipo
se conserva el arte anterior hasta que la nueva textura y todos sus anclajes
están disponibles. Se mantienen como máximo dos apariencias personalizadas sin
usuarios; las generaciones pendientes que dejan de usarse se cancelan.

La marcha conserva rumbo y fase entre muestras repetidas. Una falta breve de
desplazamiento interpolado no vuelve a seleccionar el apuntado. Al activar una
partida se restablecen los relojes visuales con el tiempo real del snapshot,
evitando heredar los fotogramas dibujados por la pantalla de carga.

`--sprites-smoke` comprueba las 24 vistas distintas, las 480 celdas, sus anclajes,
el cruce de 345° a 15°, los estados de control y el giro a 30, 60 y 120 FPS.
Las regresiones de cadencia añaden 90 y 144 FPS, muestras a 20/60 Hz con jitter,
pérdida de muestras, carga, nueva vida, caché compartida y equipo en preparación.
`--preview-wizards=turntable` permite capturar una vuelta de los cinco magos.

La revisión y el estado de validación están en
[REVISION-SPRITES-24-DIRECCIONES.md](REVISION-SPRITES-24-DIRECCIONES.md).

### Atlas fuente conservados

Cada PNG tiene **1254 × 1254 píxeles**, canal alfa y una cuadrícula de **4 × 4**. Las celdas miden 313,5 píxeles: el código utiliza las divisiones reales del atlas y evita truncar sus coordenadas.

Filas: frente/sur, izquierda/oeste, espalda/norte y derecha/este. Columnas: reposo, paso A, paso B y lanzamiento. La marcha utiliza las dos poses de paso y el balanceo depende de la distancia recorrida. La carga y el lanzamiento continuo usan la cuarta columna; los eventos instantáneos también activan brevemente esa pose. La congelación detiene los pasos. Al morir se oculta el cuerpo y aparece el fantasma; al reaparecer se restaura el sprite.

`atlases.json` guarda los anclajes de pies, ojos y lanzamiento. Los pies se han
registrado de nuevo en las 80 poses fuente: centro inferior de las botas base
del Equilibrado y franja inferior de la silueta principal en los otros cuatro
magos, excluyendo partículas sueltas. Se conserva el mismo esqueleto al cambiar
el equipo. En los PNG de especialidad se descartan los restos de la siguiente
fila que invadían el espacio bajo los pies; la composición modular del
Equilibrado conserva su celda completa.

`WizardSprites.cs` conserva estas fuentes, genera los atlas de combate y comparte sus texturas. Los sprites se orientan hacia la cámara y respetan la profundidad del escenario.

Desde v0.12.9, `WizardMotion.cs` interpola posiciones confirmadas y sincroniza la alternancia de pasos y el balanceo con la distancia recorrida. La cámara sigue al sprite visible. El reposo mantiene los pies estables; parada, congelación, reaparición, teletransporte y reanudación de una práctica no conservan el arrastre anterior. `--sprites-smoke` comprueba velocidades y fases a 30, 60 y 120 FPS, con muestras de red a 20 Hz y fluctuación de llegada.

Desde v0.12.16, la marcha usa la dirección de ese desplazamiento interpolado, aunque el ratón o el joystick de apuntado miren hacia otro lado. Durante la carga, la canalización o una pose instantánea se conserva el apuntado. Cuando el lanzamiento termina, la orientación y los pasos vuelven al recorrido. La verificación comprueba las cuatro direcciones, apuntado opuesto, ambos tipos de lanzamiento y parada con los márgenes de interpolación de práctica y red.

## Colores y combate

`team-cloth.gdshader` convierte la tela azul del atlas al color azul o rojo del equipo, conservando luces y sombras. El blanco/cian del hielo, violeta del rayo, naranja del fuego y ocre de la tierra mantienen su especialidad. El anillo del suelo y el nombre refuerzan la identificación del equipo.

Vida, escudo, capacidad restante y nombre se colocan sobre el sombrero y paralelos a la cámara. Las barras no proyectan sombras. El escudo conserva su burbuja, adaptada al tamaño del personaje. Recibir daño en la vida produce un breve destello. Las reglas de daño y los multiplicadores siguen en el servidor; los sprites solo representan su estado.

Las texturas se importan sin pérdida, con alfa y mipmaps. El exportador incluye explícitamente `atlases.json`. No hace falta instalar herramientas de imágenes para compilar o jugar.

## Origen y validación

Arte original generado para este proyecto con la herramienta integrada **`image_gen.imagegen`**, sin utilizar recursos de Magicka. El diseño y los cinco prompts completos están en [wizard-prompts.json](art/wizard-prompts.json). Se conservan las hojas completas; el juego selecciona sus regiones sin modificar los PNG.

`--sprites-smoke` conserva las 120 combinaciones cardinales anteriores y añade las comprobaciones de 24 orientaciones descritas arriba. Incluye color de equipo, cambios de arma, eventos instantáneos, congelación, muerte, reaparición y limpieza. La CI lo ejecuta cuando se solicita compilar, en Linux y en el paquete Windows exportado.

### Consistencia de las proyecciones

`CheckWizardProjection` comprueba cabeza rígida, báculo recto, pies fijos,
ausencia de pliegues e inversión subpíxel en los cinco magos, ocho familias y
equipo combinado. Una imagen sintética colorea cada celda de forma distinta
para detectar cualquier mezcla entre poses o vistas. Su ejecución requiere
compilar el cliente y queda pendiente hasta que se solicite.

`scripts/preview-wizard-consistency.gd` carga el compositor del juego y reproduce
el remuestreo de combate en GDScript. Permite revisar los sprites en una copia
de los recursos con Godot estándar, sin compilar ni cargar el cliente C#.

```sh
godot --headless --path src/Arcana.Client \
  --script "$PWD/scripts/preview-wizard-consistency.gd" \
  -- "$PWD" "$PWD/capturas"
```

El proyecto de prueba debe contener `Menus/Equipment` y `Assets/Wizards`.
Se generan las 480 combinaciones base, un resumen de las cinco clases, las ocho
familias de equipo y dos conjuntos combinados. Con `GEAR_TURNTABLE=1` también
se guardan 768 celdas equipadas. El manifiesto incluye los hashes del compositor,
el generador C# y los metadatos.

![Proyección CPU: cinco clases y cuatro poses, con referencia de suelo](images/wizard-consistency-overview.png)

Columnas: Equilibrado, Piromante, Criomante, Tempestario y Geomante.
Filas: reposo sur, paso A este, paso B norte y lanzamiento oeste.

![Proyección CPU: ocho familias, con el mismo rostro y agarre](images/wizard-equipment-consistency.png)

Columnas: vida, escudo, fuego, agua, hielo, rayo, arcano y roca. Las filas
recorren las cuatro poses en ángulos intermedios de 30°, 120°, 210° y 300°.

![Proyección CPU: piezas de familias distintas](images/wizard-mixed-equipment-consistency.png)
