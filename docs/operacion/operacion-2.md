# Operacion · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/raspberry-auto-update.py](#script-1)
- [scripts/raspberry-generations.py](#script-2)
- [scripts/review-equipment.gd](#script-3)
- [scripts/review-worn-gear.gd](#script-4)
- [scripts/rolling_deploy.py](#script-5)
- [scripts/server_security.py](#script-6)

<a id="script-1"></a>

## scripts/raspberry-auto-update.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py).

Actualiza el servidor Docker desde la última Release estable; Python estándar.

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L260"]
    n1["Fin de esta ruta"]
    n2{"¿args.action == &#x27;install&#x27;? · L272"}
    n3["install · L273"]
    n4["Abrir contexto de open · L276"]
    n5["fcntl.flock, log, run · L277–282"]
    n6["STATE.mkdir · L275"]
    n7{"¿os.geteuid() != 0? · L270"}
    n8["parser.error · L271"]
    n9["argparse.ArgumentParser, parser.add_subparsers, sub.add_parser · L261–269"]
    n3 --> n1
    n2 -->|Sí| n3
    n5 --> n1
    n4 --> n5
    n6 --> n4
    n2 -->|No| n6
    n8 --> n2
    n7 -->|Sí| n8
    n7 -->|No| n2
    n9 --> n7
    n0 --> n9
```

<details>
<summary>Funciones y líneas de referencia</summary>

[log](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L26), [write_json](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L30), [command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L36), [compose_command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L43), [get_json](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L54), [install](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L192), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L260), [base_command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L73), [container](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L80), [status](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L88), [fetch_source](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L113), [image_command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L117), [build](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L122), [start](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L129), [wait_healthy](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L135), [run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-auto-update.py#L146).

</details>

<a id="script-2"></a>

## scripts/raspberry-generations.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-generations.py).

Instala y supervisa actualizaciones de Arcana Arena sin cortar partidas.

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L142"]
    n1["Fin de esta ruta"]
    n2["Abrir contexto de open · L168"]
    n3{"¿not stopped? · L182"}
    n4["marker.exists, marker.unlink, updater.run · L183–191"]
    n5["signal.signal · L177–181"]
    n6{"¿args.action == &#x27;run&#x27;? · L175"}
    n7["updater.run · L176"]
    n8["Intentar fcntl.flock · L170"]
    n9["touch, log · L172–174"]
    n10{"¿args.action == &#x27;status&#x27;? · L163"}
    n11["Devolver control · L167"]
    n12["updater.load, json.dumps, updater.lifecycle · L164–166"]
    n13["STATE.mkdir, RollingUpdater, json.loads · L161–162"]
    n14{"¿args.action == &#x27;install&#x27;? · L159"}
    n15["Devolver control · L160"]
    n16["install, map, args.backend_ports.split · L160"]
    n17{"¿args.action == &#x27;prepare&#x27;? · L157"}
    n18["Devolver control · L158"]
    n19["prepare · L158"]
    n20{"¿os.geteuid() != 0? · L155"}
    n21["parser.error · L156"]
    n22["sub.add_parser, parser.parse_args · L151–154"]
    n23{"¿Otro elemento de (&#x27;install&#x27;, &#x27;prepare&#x27;)? · L145"}
    n24["sub.add_parser, setup.add_argument, Path.cwd · L146–150"]
    n25["argparse.ArgumentParser, parser.add_subparsers · L143–144"]
    n3 -->|Sí| n4
    n4 -->|Si continúa| n3
    n3 -->|Fin del bucle| n1
    n5 --> n3
    n7 --> n5
    n6 -->|Sí| n7
    n6 -->|No| n5
    n8 -->|Normal| n6
    n9 --> n6
    n8 -->|BlockingIOError| n9
    n2 --> n8
    n11 --> n1
    n12 --> n11
    n10 -->|Sí| n12
    n10 -->|No| n2
    n13 --> n10
    n15 --> n1
    n16 --> n15
    n14 -->|Sí| n16
    n14 -->|No| n13
    n18 --> n1
    n19 --> n18
    n17 -->|Sí| n19
    n17 -->|No| n14
    n21 --> n17
    n20 -->|Sí| n21
    n20 -->|No| n17
    n22 --> n20
    n23 -->|Sí| n24
    n24 -->|Si continúa| n23
    n23 -->|Fin del bucle| n22
    n25 --> n23
    n0 --> n25
```

<details>
<summary>Funciones y líneas de referencia</summary>

[prepare](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-generations.py#L20), [legacy_cron_conflict](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-generations.py#L43), [install](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-generations.py#L55), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-generations.py#L142), [stop](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/raspberry-generations.py#L178).

</details>

<a id="script-3"></a>

## scripts/review-equipment.gd

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de review-equipment.gd"]
    n1["_initialize · L24"]
    n2["Invoca _run.call_deferred"]
    n3["_test · L27"]
    n4["Invoca push_error"]
    n5["_run · L32"]
    n6["Invoca Vector2i, path.is_empty, DirAccess.make_dir_recursive_absolute"]
    n7["_verify · L84"]
    n8["Invoca Plate.instantiate, root.add_child, _test"]
    n9["_check_profile · L136"]
    n10["Invoca image.clear_mipmaps, Vector2i, image.duplicate"]
    n11["_add · L159"]
    n12["Invoca Plate.instantiate, card.call, page.add_child"]
    n13["_label · L166"]
    n14["Invoca page.draw_string, Vector2"]
    n15["_icon · L171"]
    n16["Invoca page.draw_texture_rect, Icons.icon, Rect2"]
    n17["_back · L174"]
    n18["Invoca page.draw_rect, Rect2, page.draw_line"]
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
    n0 --> n17
    n17 --> n18
```

<details>
<summary>Funciones y líneas de referencia</summary>

[_initialize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L24), [_test](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L27), [_run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L32), [_verify](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L84), [_check_profile](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L136), [_add](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L159), [_label](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L166), [_icon](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L171), [_back](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-equipment.gd#L174).

</details>

<a id="script-4"></a>

## scripts/review-worn-gear.gd

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de review-worn-gear.gd"]
    n1["_initialize · L24"]
    n2["Invoca _run.call_deferred"]
    n3["_run · L27"]
    n4["Invoca path.is_empty, w.setup, push_error"]
    n5["_capture · L92"]
    n6["Invoca page.queue_redraw, root.get_texture, get_image"]
    n7["_label · L100"]
    n8["Invoca page.draw_string, Vector2"]
    n9["_icon · L105"]
    n10["Invoca Art.icon, Vector4i, page.draw_texture_rect"]
    n11["_pedestal · L109"]
    n12["Invoca page.draw_set_transform, Vector2, page.draw_circle"]
    n13["_draw · L116"]
    n14["Invoca page.draw_rect, Rect2, _label"]
    n15["_family · L136"]
    n16["Invoca Vector2, int, Color"]
    n17["_steps · L164"]
    n18["Invoca Vector2, page.draw_rect, Rect2"]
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
    n0 --> n17
    n17 --> n18
```

<details>
<summary>Funciones y líneas de referencia</summary>

[_initialize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L24), [_run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L27), [_capture](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L92), [_label](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L100), [_icon](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L105), [_pedestal](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L109), [_draw](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L116), [_family](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L136), [_steps](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/review-worn-gear.gd#L164).

</details>

<a id="script-5"></a>

## scripts/rolling_deploy.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/rolling_deploy.py).

Cambio de destino nginx con dos contenedores y retirada solo tras vaciar partidas y diarios.

El gráfico sigue la rutina run. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Rutina run · L158"]
    n1["Fin de esta ruta"]
    n2["self.write_json, self.reap, self.log · L193–196"]
    n3["Intentar self.updater.wait_healthy, self.lifecycle, self.write_json · L181–187"]
    n4["Propagar excepción · L192"]
    n5["Salida por excepción"]
    n6["self.write_json · L191"]
    n7["self.updater.fetch_source, self.updater.build, self.candidate · L174–179"]
    n8{"¿state[&#x27;retiring&#x27;]? · L172"}
    n9["Devolver control · L173"]
    n10["self.log · L173"]
    n11{"¿tuple(map(int, tag[1:].split(&#x27;.&#x27;))) &lt;= tuple(map(int,…? · L170"}
    n12["Devolver control · L171"]
    n13["self.log · L171"]
    n14["Asignar old · L169"]
    n15{"¿self.file.exists()? · L159"}
    n16["self.reap, self.recover, json.loads · L160"]
    n17["self.updater.status, base.rsplit, self.lifecycle · L165–168"]
    n18{"¿not container or not container[&#x27;State&#x27;][&#x27;Running&#x27;]? · L163"}
    n19["self.log · L164"]
    n20["self.updater.container · L162"]
    n2 --> n1
    n3 -->|Normal| n2
    n4 --> n5
    n6 --> n4
    n3 -->|Exception| n6
    n7 --> n3
    n9 --> n1
    n10 --> n9
    n8 -->|Sí| n10
    n8 -->|No| n7
    n12 --> n1
    n13 --> n12
    n11 -->|Sí| n13
    n11 -->|No| n8
    n14 --> n11
    n16 --> n14
    n15 -->|Sí| n16
    n17 --> n14
    n19 --> n17
    n18 -->|Sí| n19
    n18 -->|No| n17
    n20 --> n18
    n15 -->|No| n20
    n0 --> n15
```

<details>
<summary>Funciones y líneas de referencia</summary>

[lifecycle](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/rolling_deploy.py#L23), [switch](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/rolling_deploy.py#L39), [remove](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/rolling_deploy.py#L59), [candidate](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/rolling_deploy.py#L70), [recover](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/rolling_deploy.py#L112), [reap](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/rolling_deploy.py#L136), [run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/rolling_deploy.py#L158).

</details>

<a id="script-6"></a>

## scripts/server_security.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py).

Verificación local de versiones e aislamiento de montajes de Arcana.

El gráfico sigue la rutina validate_compose. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Rutina validate_compose · L135"]
    n1["Fin de esta ruta"]
    n2{"¿not {&#x27;/app/data&#x27;, &#x27;/app/logs&#x27;}.issubset(seen)? · L168"}
    n3["Propagar excepción · L169"]
    n4["Salida por excepción"]
    n5{"¿Otro elemento de server.get(&#x27;volumes&#x27;, [])? · L150"}
    n6["mount.get, seen.add, safe_bind · L151–167"]
    n7["set · L149"]
    n8{"¿&#x27;ALL&#x27; not in server.get(&#x27;cap_drop&#x27;, []) or not security or any((x not in…? · L147"}
    n9["Propagar excepción · L148"]
    n10["server.get · L146"]
    n11{"¿server.get(&#x27;privileged&#x27;) or server.get(&#x27;devices&#x27;) or…? · L140"}
    n12["Propagar excepción · L145"]
    n13["Asignar server · L139"]
    n14{"¿set(config.get(&#x27;services&#x27;, {})) != {&#x27;server&#x27;}? · L137"}
    n15["Propagar excepción · L138"]
    n3 --> n4
    n2 -->|Sí| n3
    n2 -->|No| n1
    n5 -->|Sí| n6
    n6 -->|Si continúa| n5
    n5 -->|Fin del bucle| n2
    n7 --> n5
    n9 --> n4
    n8 -->|Sí| n9
    n8 -->|No| n7
    n10 --> n8
    n12 --> n4
    n11 -->|Sí| n12
    n11 -->|No| n10
    n13 --> n11
    n15 --> n4
    n14 -->|Sí| n15
    n14 -->|No| n13
    n0 --> n14
```

<details>
<summary>Funciones y líneas de referencia</summary>

[trusted_signers](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L24), [git](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L38), [verify_tag](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L46), [fetch_release](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L77), [safe_bind](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L98), [safe_volume](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L107), [docker_query](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L126), [validate_compose](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L135), [validate_template](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_security.py#L172).

</details>
