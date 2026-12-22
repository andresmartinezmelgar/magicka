# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [dashboard/tests/public-data.test.mjs](#script-1)
- [dashboard/tests/responsive.test.mjs](#script-2)
- [dashboard/tests/selection-view.test.mjs](#script-3)
- [scripts/check-battle-ui.gd](#script-4)
- [scripts/check-biome-projection.gd](#script-5)
- [scripts/check-biomes.sh](#script-6)

<a id="script-1"></a>

## dashboard/tests/public-data.test.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/public-data.test.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en public-data.test.mjs"]
    n1["consulta automática pública, sin sesión y con histórico separado del directo · L20"]
    n2["Invoca async, fixture, requests.push"]
    n3["304 conserva los datos y usa ETag sin descargar otra copia del mes · L32"]
    n4["Invoca async, fixture, requests.push"]
    n5["la pestaña oculta no consulta y vuelve a leer al hacerse visible · L40"]
    n6["Invoca async, fixture, response"]
    n7["detener o cambiar de fuente cancela respuestas antiguas · L49"]
    n8["Invoca async, fixture, Promise"]
    n9["un fallo del directo conserva participantes históricos e informa del error · L57"]
    n10["Invoca async, fixture, url.endsWith"]
    n11["rechaza respuestas incompatibles y mantiene acotado el contenido · L64"]
    n12["Invoca async, fixture, response"]
    n13["el panel local resuelve la URL de Firestore y el panel remoto usa su propio origen · L69"]
    n14["Invoca async, assert.match, response"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
    n0 --> n5
    n5 --> n6
    n0 --> n7
    n7 --> n8
    n0 --> n9
    n9 --> n10
    n0 --> n11
    n11 --> n12
    n0 --> n13
    n13 --> n14
```

<details>
<summary>Funciones y líneas de referencia</summary>

[fixture](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/public-data.test.mjs#L6), [tick](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/public-data.test.mjs#L16), [page](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/public-data.test.mjs#L18), [response](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/public-data.test.mjs#L19).

</details>

<a id="script-2"></a>

## dashboard/tests/responsive.test.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/responsive.test.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en responsive.test.mjs"]
    n1["la etiqueta accesible de una tabla ancha no se posiciona fuera de su propio scroll · L10"]
    n2["Invoca selectorBody, assert.match"]
    n3["el modo móvil ocupa el viewport completo y contiene las tablas y cuadrículas · L22"]
    n4["Invoca css.split, assert.ok, assert.match"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
```

<a id="script-3"></a>

## dashboard/tests/selection-view.test.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/selection-view.test.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en selection-view.test.mjs"]
    n1["oculta métricas antiguas o sin modo identificado sin fabricar ceros · L5"]
    n2["Invoca selectionUsage, assert.equal, hasSelectionData"]
    n3["muestra tiempos y porcentajes válidos, incluido cero, y omite las métricas desconocidas · L16"]
    n4["Invoca selectionDetails, selectionUsage, assert.match"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
```

<a id="script-4"></a>

## scripts/check-battle-ui.gd

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd).

```mermaid
flowchart TD
    n0["Casos registrados en check-battle-ui.gd"]
    n1["_initialize · L16"]
    n2["Invoca OS.get_cmdline_user_args, args.has, printerr"]
    n3["_check · L26"]
    n4["Invoca print"]
    n5["_wait · L31"]
    n6["Invoca _write"]
    n7["_write · L39"]
    n8["Invoca root.get_texture, get_image, save_png"]
    n9["_shot · L44"]
    n10["Invoca _write, print"]
    n11["_size · L50"]
    n12["_play · L54"]
    n13["Invoca _size, _wait, main.call"]
    n14["_table · L77"]
    n15["Invoca touch.is_processing_input, hud.set, _wait"]
    n16["_spells · L103"]
    n17["Invoca hud.get_node, _check, touch.get_node"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
    n0 --> n5
    n5 --> n6
    n0 --> n7
    n7 --> n8
    n0 --> n9
    n9 --> n10
    n0 --> n11
    n0 --> n12
    n12 --> n13
    n0 --> n14
    n14 --> n15
    n0 --> n16
    n16 --> n17
```

<details>
<summary>Funciones y líneas de referencia</summary>

[_initialize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L16), [_check](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L26), [_wait](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L31), [_write](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L39), [_shot](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L44), [_size](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L50), [_play](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L54), [_table](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L77), [_spells](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L103), [_options](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L135), [_feedback](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L178), [_survival](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L206), [_run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-battle-ui.gd#L244).

</details>

<a id="script-5"></a>

## scripts/check-biome-projection.gd

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-biome-projection.gd).

```mermaid
flowchart TD
    n0["Casos registrados en check-biome-projection.gd"]
    n1["_initialize · L4"]
    n2["Invoca OS.get_cmdline_user_args, has, quit"]
    n3["_launch · L10"]
    n4["Invoca load, instantiate, root.add_child"]
    n5["_on_added · L15"]
    n6["Invoca item.get_parent, Vector2i, Image.create_empty"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
    n0 --> n5
    n5 --> n6
```

<details>
<summary>Funciones y líneas de referencia</summary>

[_initialize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-biome-projection.gd#L4), [_launch](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-biome-projection.gd#L10), [_on_added](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-biome-projection.gd#L15).

</details>

<a id="script-6"></a>

## scripts/check-biomes.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-biomes.sh).

```mermaid
flowchart TD
    n0["Elegir modo móvil o escritorio"]
    n1["Iniciar cliente preparado con pantalla disponible"]
    n2["Recorrer los diez biomas"]
    n3["Comprobar salida y guardar capturas"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```
