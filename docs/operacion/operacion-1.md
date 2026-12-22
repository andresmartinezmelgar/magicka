# Operacion · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/arcana_rolling_update.py](#script-1)
- [scripts/capture-menu-tour.gd](#script-2)
- [scripts/firebase-tests/authorize-domain.cjs](#script-3)
- [scripts/generate-soundtrack.py](#script-4)
- [scripts/install-updater-security.py](#script-5)
- [scripts/preview-wizard-consistency.gd](#script-6)

<a id="script-1"></a>

## scripts/arcana_rolling_update.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py).

Actualización por generaciones; nunca sustituye un proceso que tiene partidas activas.

El gráfico sigue la rutina run. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Rutina run · L377"]
    n1["Fin de esta ruta"]
    n2["self.save, stable_tag, get_json · L395–397"]
    n3{"¿not force_check and now &lt; data.get(&#x27;next_check&#x27;, 0)? · L393"}
    n4["Devolver control · L394"]
    n5["time.time · L392"]
    n6{"¿queued and (not data[&#x27;retiring&#x27;])? · L390"}
    n7["data.pop, self.save · L391"]
    n8["self.reconcile, data.get · L388–389"]
    n9{"¿gateway is None or not gateway[&#x27;State&#x27;][&#x27;Running&#x27;] or current is None or…? · L385"}
    n10["Devolver control · L387"]
    n11["log · L386"]
    n12["self.managed · L384"]
    n13{"¿gateway is not None? · L380"}
    n14{"¿gateway[&#x27;Id&#x27;] != data.get(&#x27;gateway_id&#x27;) or labels.get(OWNER) !=…? · L382"}
    n15["RuntimeError · L383"]
    n16["get · L381"]
    n17["self.load, inspect · L378–379"]
    n2 --> n1
    n4 --> n1
    n3 -->|Sí| n4
    n3 -->|No| n2
    n5 --> n3
    n7 --> n5
    n6 -->|Sí| n7
    n6 -->|No| n5
    n8 --> n6
    n10 --> n1
    n11 --> n10
    n9 -->|Sí| n11
    n9 -->|No| n8
    n12 --> n9
    n15 --> n12
    n14 -->|Sí| n15
    n14 -->|No| n12
    n16 --> n14
    n13 -->|Sí| n16
    n13 -->|No| n12
    n17 --> n13
    n0 --> n17
```

<details>
<summary>Funciones y líneas de referencia</summary>

[log](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L25), [command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L29), [write_json](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L35), [get_json](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L51), [compose_command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L71), [inspect](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L81), [load](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L115), [save](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L126), [publish](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L129), [managed](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L139), [lifecycle](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L149), [admission](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L158), [healthy](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L167), [fetch_source](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L182), [build](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L186), [node](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L192), [create_node](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L200), [remove](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L284), [reap](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L298), [promote](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L315), [rollback](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L323), [reconcile](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L334), [update](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L354), [run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L377), [bootstrap](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/arcana_rolling_update.py#L399).

</details>

<a id="script-2"></a>

## scripts/capture-menu-tour.gd

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de capture-menu-tour.gd"]
    n1["_initialize · L11"]
    n2["Invoca _run.call_deferred"]
    n3["_check · L14"]
    n4["Invoca push_error"]
    n5["_ticks · L19"]
    n6["Invoca _save"]
    n7["_save · L27"]
    n8["Invoca root.get_texture, get_image, _check"]
    n9["_active · L32"]
    n10["Invoca get_nodes_in_group, layers.filter, node.is_processing"]
    n11["_capture · L38"]
    n12["Invoca _ticks, _active, quit"]
    n13["_click · L55"]
    n14["Invoca _active, quit, layer.get"]
    n15["_run · L82"]
    n16["Invoca DisplayServer.get_name, output.is_absolute_path, DirAccess.make_dir_recursive_absolute"]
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
    n0 --> n15
    n15 --> n16
```

<details>
<summary>Funciones y líneas de referencia</summary>

[_initialize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd#L11), [_check](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd#L14), [_ticks](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd#L19), [_save](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd#L27), [_active](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd#L32), [_capture](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd#L38), [_click](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd#L55), [_run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/capture-menu-tour.gd#L82).

</details>

<a id="script-3"></a>

## scripts/firebase-tests/authorize-domain.cjs

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/firebase-tests/authorize-domain.cjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de authorize-domain.cjs"]
    n1["Evaluar authorize-domain.cjs"]
    n2["Operaciones del módulo: require, console.log, process.exit"]
    n0 --> n1
    n1 --> n2
```

<a id="script-4"></a>

## scripts/generate-soundtrack.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-soundtrack.py).

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L141"]
    n1["Fin de esta ruta"]
    n2["write_text, json.dumps · L160–164"]
    n3["Abrir contexto de tempfile.TemporaryDirectory · L144"]
    n4{"¿Otro elemento de compose().items()? · L145"}
    n5["wave.open, output.setnchannels, output.setsampwidth · L146–159"]
    n6["DESTINATION.mkdir · L142–143"]
    n2 --> n1
    n4 -->|Sí| n5
    n5 -->|Si continúa| n4
    n4 -->|Fin del bucle| n2
    n3 --> n4
    n6 --> n3
    n0 --> n6
```

<details>
<summary>Funciones y líneas de referencia</summary>

[frequency](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-soundtrack.py#L26), [add](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-soundtrack.py#L30), [note](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-soundtrack.py#L37), [percussion](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-soundtrack.py#L57), [reverb](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-soundtrack.py#L70), [compose](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-soundtrack.py#L77), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-soundtrack.py#L141).

</details>

<a id="script-5"></a>

## scripts/install-updater-security.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/install-updater-security.py).

Actualiza solo el supervisor progresivo existente, sin reiniciar contenedores.

El gráfico sigue la entrada audit_live. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada audit_live · L42"]
    n1["Fin de esta ruta"]
    n2["print · L76"]
    n3{"¿Otro elemento de instances? · L48"}
    n4["re.fullmatch, docker_query, get · L49–75"]
    n5{"¿state.get(&#x27;pending&#x27;)? · L46"}
    n6["Propagar excepción · L47"]
    n7["Salida por excepción"]
    n8["json.loads, read_text, state.get · L44–45"]
    n2 --> n1
    n3 -->|Sí| n4
    n4 -->|Si continúa| n3
    n3 -->|Fin del bucle| n2
    n6 --> n7
    n5 -->|Sí| n6
    n5 -->|No| n3
    n8 --> n5
    n0 --> n8
```

<details>
<summary>Funciones y líneas de referencia</summary>

[run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/install-updater-security.py#L24), [atomic](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/install-updater-security.py#L29), [audit_live](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/install-updater-security.py#L42), [install](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/install-updater-security.py#L79).

</details>

<a id="script-6"></a>

## scripts/preview-wizard-consistency.gd

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de preview-wizard-consistency.gd"]
    n1["load_art · L13"]
    n2["Invoca path.replace, art.has, Image.load_from_file"]
    n3["assemble · L22"]
    n4["Invoca int, load_art, wardrobe.compose"]
    n5["smooth · L40"]
    n6["Invoca clampf"]
    n7["sample_pixel · L44"]
    n8["Invoca image.get_width, image.get_height, image.get_pixel"]
    n9["render_cell · L50"]
    n10["Invoca int, eyes.is_empty, eyes.size"]
    n11["place_grounded · L103"]
    n12["Invoca int, Vector2i, roundi"]
    n13["save_sheet · L115"]
    n14["Invoca sheet.save_png, roster.append, print"]
    n15["_initialize · L120"]
    n16["Invoca OS.get_cmdline_user_args, args.size, DirAccess.make_dir_recursive_absolute"]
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
    n0 --> n15
    n15 --> n16
```

<details>
<summary>Funciones y líneas de referencia</summary>

[load_art](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd#L13), [assemble](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd#L22), [smooth](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd#L40), [sample_pixel](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd#L44), [render_cell](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd#L50), [place_grounded](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd#L103), [save_sheet](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd#L115), [_initialize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/preview-wizard-consistency.gd#L120).

</details>
