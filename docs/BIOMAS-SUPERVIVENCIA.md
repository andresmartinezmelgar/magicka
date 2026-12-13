# Biomas de Supervivencia

[Vídeo de la partida en las ruinas](images/biomas/Arcana-Biomas.mp4) · [Controles y efectos de combate](HUD-ARCANO.md) · [Otros mapas](MAPAS.md)

![Partida local de Supervivencia en las ruinas con los controles táctiles](images/biomas/Partida.png)

## La misma semilla antes y después

Cada pareja de PNG muestra el mismo mapa con la cámara centrada, el mismo zoom y la interfaz móvil a 800 × 450. La columna izquierda de imágenes corresponde a la revisión [b64c59d](https://github.com/andresmartinezmelgar/magicka/commit/b64c59d6cfc5665e2bec17adfe98e77436bb14e1). Las imágenes se pueden abrir a tamaño completo.

| Bioma y semilla | Antes | Ahora |
| --- | --- | --- |
| **Bosque ancestral** · 17 <br>Senderos de tierra, claros de hierba, pinos y hojas al viento. | [![Bosque ancestral antes](images/biomas/antes/Forest.png)](images/biomas/antes/Forest.png) | [![Bosque ancestral ahora](images/biomas/Forest.png)](images/biomas/Forest.png) |
| **Ciudad olvidada** · 3 <br>Calles adoquinadas, plazas con ribetes de cobre, tejados y faroles. | [![Ciudad olvidada antes](images/biomas/antes/City.png)](images/biomas/antes/City.png) | [![Ciudad olvidada ahora](images/biomas/City.png)](images/biomas/City.png) |
| **Ruinas cubiertas de musgo** · 2 <br>Losas erosionadas, juntas de musgo y columnas rotas. | [![Ruinas cubiertas de musgo antes](images/biomas/antes/Ruins.png)](images/biomas/antes/Ruins.png) | [![Ruinas cubiertas de musgo ahora](images/biomas/Ruins.png)](images/biomas/Ruins.png) |
| **Santuario lunar** · 0 <br>Piedra azul, un disco astronómico en la sala central y altares de media luna. | [![Santuario lunar antes](images/biomas/antes/Sanctuary.png)](images/biomas/antes/Sanctuary.png) | [![Santuario lunar ahora](images/biomas/Sanctuary.png)](images/biomas/Sanctuary.png) |
| **Oasis de arenisca** · 7 <br>Dunas, tramos de calzada semienterrados, palmeras y agua en la orilla. | [![Oasis de arenisca antes](images/biomas/antes/Desert.png)](images/biomas/antes/Desert.png) | [![Oasis de arenisca ahora](images/biomas/Desert.png)](images/biomas/Desert.png) |
| **Fortaleza de hielo** · 14 <br>Placas agrietadas, márgenes nevados, abetos y copos en movimiento. | [![Fortaleza de hielo antes](images/biomas/antes/Frozen.png)](images/biomas/antes/Frozen.png) | [![Fortaleza de hielo ahora](images/biomas/Frozen.png)](images/biomas/Frozen.png) |
| **Caldera de obsidiana** · 8 <br>Basalto, fisuras de brillo variable, lava y brasas. | [![Caldera de obsidiana antes](images/biomas/antes/Volcanic.png)](images/biomas/antes/Volcanic.png) | [![Caldera de obsidiana ahora](images/biomas/Volcanic.png)](images/biomas/Volcanic.png) |
| **Gruta de cristal** · 9 <br>Facetas violetas, vetas frías y grupos de cristales turquesa y amatista. | [![Gruta de cristal antes](images/biomas/antes/Crystal.png)](images/biomas/antes/Crystal.png) | [![Gruta de cristal ahora](images/biomas/Crystal.png)](images/biomas/Crystal.png) |
| **Marisma encantada** · 22 <br>Charcas con ondas, juncos, nenúfares y pasamanos de madera. | [![Marisma encantada antes](images/biomas/antes/Marsh.png)](images/biomas/antes/Marsh.png) | [![Marisma encantada ahora](images/biomas/Marsh.png)](images/biomas/Marsh.png) |
| **Jardín de hongos** · 1 <br>Micelio, manchas de liquen, setas moteadas y esporas. | [![Jardín de hongos antes](images/biomas/antes/Fungal.png)](images/biomas/antes/Fungal.png) | [![Jardín de hongos ahora](images/biomas/Fungal.png)](images/biomas/Fungal.png) |

## Qué cambia durante la partida

El cliente lee el bioma y los planos que ya genera cada sector de Supervivencia. [El material del terreno](../src/Arcana.Client/Biomes/Terrain.gdshader) usa coordenadas del mundo para mantener la continuidad en las juntas. Los senderos, la lava, el hielo y el agua son acabados visuales. Se conservan las zonas transitables, las colisiones, el daño, las semillas y los destinos de los portales.

[La decoración](../src/Arcana.Client/Biomes/Scenery.gd) reserva margen alrededor del suelo, teniendo en cuenta la inclinación de la cámara. Se agrupa en una malla adicional por sector decorado. Al pasar por un portal, el cliente reutiliza los sectores ya cargados. El generador de adornos usa su propia secuencia aleatoria, independiente de las oleadas y del botín.

Las partículas ambientales respetan **Partículas de la interfaz** en el perfil y la pausa. El modo alto admite 88 instancias y el reducido 26. El automático reduce la densidad por debajo de 45 FPS o cuando el cliente detecta una oleada de al menos 12 enemigos visibles. Desactivarlas oculta la capa ambiental. Las ondas y el brillo de la lava forman parte del material del terreno.

## Verificación

Las capturas proceden de Godot 4.5.2 .NET en Linux con OpenGL por software. El vídeo contiene 109 fotogramas de una partida local con controles táctiles, a 20 fotogramas por segundo de simulación. El contador visible mide el entorno de captura. Las pruebas utilizan los ensamblados existentes del cliente y los recursos de esta rama. El APK r723 es anterior a este cambio.

Con el cliente .NET ya preparado y una pantalla disponible, estos comandos ejecutan el recorrido del juego y guardan los PNG en carpetas distintas.

```bash
export GODOT=/ruta/al/ejecutable/de/Godot
bash scripts/check-biomes.sh artifacts/biomas/movil mobile
bash scripts/check-biomes.sh artifacts/biomas/escritorio desktop
```

[El recorrido](../scripts/check-biomes.sh) comprueba los 48 sectores de cada una de las diez semillas, el material compartido, la decoración y la ausencia de nuevas colisiones. [La prueba de proyección](../scripts/check-biome-projection.gd) contrasta los vértices decorativos con las celdas transitables, tanto en planta como desde la cámara. [La prueba de combate](../scripts/check-battle-ui.gd) recorre las opciones de partículas y verifica su retirada al pasar a un duelo.
