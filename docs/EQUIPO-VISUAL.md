# Equipo de Arcana Arena

Una pieza conserva su emblema al pasar del inventario al equipo del mago. La forma distingue la familia, el metal indica la calidad y las muescas del medallón cuentan las mejoras.

![Las seis ranuras y las nueve familias](images/equipo/Familias.png)

## Cómo leer una ficha

- **Familia.** Mixto lleva una piedra facetada. Vida usa hojas, Escudo un blasón, Fuego una llama, Agua una gota, Frío un copo, Rayo un relámpago, Arcano un ojo y Tierra una roca. Los emblemas mantienen su orientación incluso en el bastón inclinado.
- **Calidad.** Plata, Oro, Platino, Diamante y Mítico cambian el metal, los remates y el número de estrellas bajo la pieza. En partida se mantienen el borde y el distintivo de calidad.
- **Nivel.** Cada mejora ilumina otra muesca y un segmento. En +3 aparecen engastes de plata, en +6 se añaden adornos de oro y en +9 se completa la filigrana. En +10 brillan los remates y la barra cambia a dorado.
- **Suelo.** El botín de Supervivencia muestra la ranura y la calidad. El cliente recibe la familia y las mejoras al recoger el objeto.
- **Partida.** La ficha usa el nivel temporal de la pieza. El perfil usa el nivel de cuenta. Se conservan los límites, costes, bonificaciones y reglas de generación.

![Misma familia y calidad en cinco etapas de mejora](images/equipo/Evolucion.png)

[Cinco calidades](images/equipo/Calidades.png) · [Once niveles del mismo anillo](images/equipo/Mejoras.png) · [Nueve familias de anillo mágico](images/equipo/Anillos.png)

## Previsualización en el cliente

Estas capturas proceden de escenas de prueba locales de Godot 4.5.2 .NET. Un adaptador temporal colocó los nuevos componentes sobre el cliente ya compilado con los datos de las pruebas. No se recompiló el código C# de esta revisión ni se ejecutó en Android.

[Inventario](images/equipo/Inventario.png) · [Tienda](images/equipo/Tienda.png) · [Mejora en Supervivencia](images/equipo/Supervivencia.png)

## Verificación de las ilustraciones

El [visor de pruebas](../scripts/review-equipment.gd) instancia las escenas de [equipo](../src/Arcana.Client/Menus/Equipment) y genera las cinco láminas de la galería. En una copia con los recursos de Godot ya importados, desde la raíz del proyecto se puede ejecutar así.

```sh
CAPTURE_DIR="$PWD/capturas-equipo" godot --path src/Arcana.Client --script "$PWD/scripts/review-equipment.gd"
```

El visor compara 270 texturas base de seis ranuras, cinco calidades y nueve familias. La matriz incluye combinaciones de diseño que el catálogo actual no sortea. También verifica 30 imágenes de botín, la reutilización de texturas y el vaciado de la ranura. Con pantalla, compara el recorte de cada medallón entre +0 y +10 sin incluir el texto ni la barra.

Las pruebas de inventario, tienda y Supervivencia de C# comprueban que las fichas reciben la ranura, calidad, familia y nivel correspondientes. Su ejecución requiere una compilación del cliente con estos cambios.
