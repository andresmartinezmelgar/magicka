# Equipo de Arcana Arena

Una pieza conserva su emblema al pasar del inventario al equipo del mago. La forma distingue la familia, el metal indica la calidad y las muescas del medallón cuentan las mejoras.

## Equipo sobre el personaje

![Las ocho familias equipadas en el mago](images/equipo/Conjuntos.png)

El inventario, el retrato de sala y la partida usan las cuatro ranuras visibles. Las botas cambian la puntera, el gorro sustituye la silueta de la cabeza y el pecho combina túnica, hombros y broche. Los dos anillos conservan sus efectos, sus fichas y su contribución al aura y a los ojos míticos. Quedan fuera del sprite y de su caché.

[Equipar por pasos](images/equipo/PorPiezas.png) · [Cambiar solo el arma](images/equipo/Armas.png) · [Las cinco calidades](images/equipo/CalidadEnMago.png) · [Mejoras sobre el personaje](images/equipo/NivelEnMago.png)

| Familia | Arma | Tocado |
| --- | --- | --- |
| Vida | Báculo de brotes | Hojas abiertas |
| Escudo | Maza solar | Yelmo con penacho |
| Fuego | Sable de brasas | Diadema de llamas |
| Agua | Tridente de marea | Cresta de ola |
| Frío | Espada de cristal | Corona de hielo |
| Rayo | Varita de chispa | Alas de relámpago |
| Arcano | Báculo lunar | Sombrero con pliegues y luna |
| Tierra | Martillo de roca | Yelmo con cuernos |

Las armas mixtas de Plata, Oro y Platino son una espada, una maza y una vara de cristal. El modelo de cada arma se dibuja en [RelicWeapons](../src/Arcana.Client/Menus/Equipment/RelicWeapons.gd). El icono lo gira en diagonal y el personaje lo sujeta por el mismo punto en todas sus poses. La posición del efecto de lanzamiento sigue el extremo o el foco de cada dibujo. Las diferencias son visuales y se mantienen las reglas de combate.

La calidad de cada pieza ya formaba parte de la apariencia de red. El campo opcional `WornDetails` añade el nivel y la familia de las piezas no míticas, y el nivel de las míticas, cuya familia sigue en `MythicOutfit`. Los niveles temporales de Supervivencia prevalecen durante la ronda. Si el servidor omite estos datos, la pieza conserva su calidad, utiliza el modelo mixto cuando falta la familia y se representa sin adornos de mejora. La apariencia no contiene identificadores del inventario.

### Manos del mago

El compositor coloca el mango sobre la palma y después dibuja los dedos. Al cambiar de manga, el guante y el mango se desplazan juntos. De frente, el objeto pasa por delante del ala del sombrero. Si la ranura de arma está vacía, el objeto de clase usa el mismo punto de agarre. Los cuatro especialistas sin ninguna pieza visible conservan sus ilustraciones originales, que ya incluyen la mano cerrada sobre el báculo.

[WornHands](../src/Arcana.Client/Menus/Equipment/WornHands.gd) dibuja el puño según la vista y la caída de la manga. Los dedos siguen la inclinación del mango mientras la base del pulgar queda junto a la muñeca. Al lanzar un hechizo, la mano libre se abre en las cuatro vistas. Parte de la mano y la manga estaban en la capa de la capucha. El compositor las dibuja por separado para que se conserven al cambiar de gorro.

![Antes y después del ajuste de dedos y muñecas](images/equipo/Manos.png)

[Mano libre en las otras tres vistas](images/equipo/ManoLibre.png) · [Comparación del agarre con r724](images/equipo/Agarre.png)

## Pruebas sobre el mago

[WornGear](../src/Arcana.Client/Menus/Equipment/WornGear.gd) es el compositor que invoca el cliente al cambiar de apariencia. Las capturas son pruebas en Godot 4.5.2 del compositor y sus poses. La partida completa, la conexión entre clientes y la APK requieren una comprobación independiente con el cliente C# compilado.

Desde la raíz del repositorio y con los recursos de Godot importados, las siguientes órdenes ejecutan las comprobaciones y la galería.

```sh
godot --headless --path src/Arcana.Client --script "$PWD/scripts/check-worn-gear.gd"
CAPTURE_DIR="$PWD/capturas-mago" godot --path src/Arcana.Client --script "$PWD/scripts/review-worn-gear.gd"
```

La prueba recorre 19 combinaciones de arma y calidad, nueve mangas, 16 poses y cinco etapas de mejora. Revisa los bordes de celda, la mano y el origen de lanzamiento. También compara los contornos de las piezas equipadas a 96 píxeles, la visibilidad de Plata, las etapas de Fuego, las cinco clases y la restauración del mago base. Los cambios de silueta y adornos se concentran en +3, +6, +9 y +10. El nivel exacto se conserva en las fichas.

La prueba de agarre inspecciona el sprite final en 3.456 poses con y sin arma equipada. Comprueba que se distingue el mango por encima y por debajo del puño y en la abertura entre los dedos. También verifica que el guante tapa el mango en los puntos de contacto y que la base del pulgar permanece fija al inclinarlo. Para la mano libre compara las cinco yemas y la muñeca en las cuatro vistas de lanzamiento y comprueba la continuidad de la manga. Se prueban nueve túnicas con la capucha de clase, el gorro de Plata y los ocho gorros míticos.

La [prueba de proyección](SPRITES-MAGOS.md) acepta `GEAR_TURNTABLE=1` para guardar las 24 vistas y cuatro poses por familia. Al pasar la carpeta de esas hojas en `GEAR_ATLASES` a la galería se obtienen 144 fotogramas de prueba a 12 fps.

## Modelos por familia

Cada familia elemental tiene un perfil propio en las seis ranuras. Las botas de Frío llevan patín, las de Arcano tienen una puntera enrollada y las de Tierra una suela dentada. Los petos van desde el manto abierto de Arcano hasta la coraza cerrada de Escudo. La vara de Vida es una rama curva y la de Rayo sigue una línea quebrada.

El anillo de oro conserva la moneda en el centro. El anillo mágico lleva ahí la piedra elemental. El aro cambia de forma según la familia y la montura evoluciona con la calidad. Los adornos de mejora siguen los bordes de cada modelo.

[Siluetas a 28 píxeles](images/equipo/Siluetas.png) · [Las ocho familias a +10](images/equipo/Maximo.png) · [Las 40 monturas elementales](images/equipo/Monturas.png)

![Las seis ranuras y las nueve familias](images/equipo/Familias.png)

## Cómo leer una ficha

- **Familia.** Mixto lleva una piedra facetada. Vida usa hojas, Escudo un blasón, Fuego una llama, Agua una gota, Frío un copo, Rayo un relámpago, Arcano un ojo y Tierra una roca. Los perfiles también se comparan sin color a tamaño reducido.
- **Calidad.** Plata, Oro, Platino, Diamante y Mítico cambian el metal, los remates y el número de estrellas bajo la pieza. En partida se mantienen el borde y el distintivo de calidad.
- **Nivel.** Cada mejora ilumina otra muesca y un segmento. En +3 aparecen engastes de plata, en +6 se añaden adornos de oro y en +9 se completa la filigrana. En +10 brillan los remates y la barra cambia a dorado.
- **Suelo.** El botín de Supervivencia muestra la ranura y la calidad. El cliente recibe la familia y las mejoras al recoger el objeto.
- **Partida.** La ficha usa el nivel temporal de la pieza. El perfil usa el nivel de cuenta. Se conservan los límites, costes, bonificaciones y reglas de generación.

![Misma familia y calidad en cinco etapas de mejora](images/equipo/Evolucion.png)

[Cinco calidades](images/equipo/Calidades.png) · [Once niveles del mismo anillo](images/equipo/Mejoras.png) · [Nueve familias de anillo mágico](images/equipo/Anillos.png)

## Referencia anterior del cliente

Las siguientes capturas muestran la distribución del inventario, la tienda y Supervivencia en la revisión anterior (`21be7d7`). Se tomaron con un adaptador en el cliente de prueba. Los sprites actuales se ven en la galería de arriba.

[Inventario](images/equipo/Inventario.png) · [Tienda](images/equipo/Tienda.png) · [Mejora en Supervivencia](images/equipo/Supervivencia.png)

## Verificación de las ilustraciones

El [visor de pruebas](../scripts/review-equipment.gd) instancia las escenas de [equipo](../src/Arcana.Client/Menus/Equipment) y genera las ocho láminas de la galería. En una copia con los recursos de Godot ya importados, desde la raíz del proyecto se puede ejecutar así.

```sh
CAPTURE_DIR="$PWD/capturas-equipo" godot --path src/Arcana.Client --script "$PWD/scripts/review-equipment.gd"
```

El visor compara 270 texturas base de seis ranuras, cinco calidades y nueve familias. La matriz incluye combinaciones de diseño que el catálogo actual no sortea. También verifica 30 imágenes de botín, la reutilización de texturas y el vaciado de la ranura. Con pantalla, compara el recorte de cada medallón entre +0 y +10 sin incluir el texto ni la barra.

El visor también reduce los sprites a 28 × 28 píxeles y descarta el color y los detalles interiores. Compara los contornos de las ocho familias en Diamante y Mítico y comprueba el anillo mágico en las tres calidades restantes. En total revisa 120 contornos agrupados por ranura y calidad.

La [comparativa histórica](images/equipo/AntesAhora.png) corresponde al paso de `21be7d7` a `43d0454`, antes de incorporar las nuevas armas.

Las pruebas de inventario, tienda y Supervivencia de C# comprueban que las fichas reciben la ranura, calidad, familia y nivel correspondientes. Su ejecución requiere una compilación del cliente con estos cambios.
