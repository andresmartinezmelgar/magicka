# Operacion · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/study-network-compression.py](#script-1)
- [scripts/study-pvp-bandwidth.py](#script-2)
- [scripts/update_deltas.py](#script-3)

<a id="script-1"></a>

## scripts/study-network-compression.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-network-compression.py).

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L65"]
    n1["Fin de esta ruta"]
    n2["json.dumps · L108"]
    n3{"¿args.output? · L105"}
    n4["args.output.parent.mkdir, args.output.write_text, json.dumps · L106–107"]
    n5["encode, json.dumps, encode.verify · L90–104"]
    n6{"¿Otro elemento de (56, 89, 192)? · L71"}
    n7["frames, map, encode · L72–89"]
    n8["argparse.ArgumentParser, parser.add_argument, parser.parse_args · L66–70"]
    n2 --> n1
    n4 --> n2
    n3 -->|Sí| n4
    n3 -->|No| n2
    n5 --> n3
    n6 -->|Sí| n7
    n7 -->|Si continúa| n6
    n6 -->|Fin del bucle| n5
    n8 --> n6
    n0 --> n8
```

<details>
<summary>Funciones y líneas de referencia</summary>

[brotli](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-network-compression.py#L20), [frames](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-network-compression.py#L44), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-network-compression.py#L65), [encode](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-network-compression.py#L26), [verify](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-network-compression.py#L35).

</details>

<a id="script-2"></a>

## scripts/study-pvp-bandwidth.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py).

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L230"]
    n1["Fin de esta ruta"]
    n2["print · L296"]
    n3{"¿args.output? · L293"}
    n4["args.output.parent.mkdir, args.output.write_text · L294–295"]
    n5["array_examples, platform.platform, platform.python_version · L276–292"]
    n6{"¿Otro elemento de boundaries? · L267"}
    n7["policy, encode.verify · L268–275"]
    n8["random.Random, rng.randrange · L264–266"]
    n9{"¿Otro elemento de (2, 4, 8, 16)? · L240"}
    n10["packets, digest.update, to_bytes · L241–263"]
    n11["argparse.ArgumentParser, parser.add_argument, parser.parse_args · L231–239"]
    n2 --> n1
    n4 --> n2
    n3 -->|Sí| n4
    n3 -->|No| n2
    n5 --> n3
    n6 -->|Sí| n7
    n7 -->|Si continúa| n6
    n6 -->|Fin del bucle| n5
    n8 --> n6
    n9 -->|Sí| n10
    n10 -->|Si continúa| n9
    n9 -->|Fin del bucle| n8
    n11 --> n9
    n0 --> n11
```

<details>
<summary>Funciones y líneas de referencia</summary>

[native_brotli](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L25), [wire](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L35), [entity_keys](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L39), [diff](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L57), [merge](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L88), [vec](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L108), [wizard](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L112), [frame_message](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L137), [packets](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L163), [policy](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L183), [measure](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L191), [array_examples](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L212), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/study-pvp-bandwidth.py#L230).

</details>

<a id="script-3"></a>

## scripts/update_deltas.py

Ejecución administrativa, por servicio o como módulo importado. Las unidades efectivas están identificadas en la cronología. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py).

Paquetes Windows por archivos y APK exacta por copia/literales. Solo biblioteca estándar.

El gráfico sigue la rutina android_patch. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Rutina android_patch · L133"]
    n1["Fin de esta ruta"]
    n2["Devolver {&#x27;bytes&#x27;: output.stat().st_size, &#x27;fullBytes&#x27;: target.stat().st_size,… · L196"]
    n3["Abrir contexto de base.open, target.open, mmap.mmap · L147"]
    n4["Abrir contexto de output.open, gzip.GzipFile · L180"]
    n5["patch.write, text.encode, struct.pack · L181–195"]
    n6{"¿not 0 &lt; len(operations) &lt;= 262144? · L178"}
    n7["ValueError · L179"]
    n8["add · L177"]
    n9{"¿Otro elemento de sorted(new_entries.values(), key=lambda e: e.header_offset)? · L153"}
    n10["body_range, add, old_entries.get · L154–176"]
    n11["zip_files · L151–152"]
    n12["Asignar operations · L139"]
    n13{"¿not 0 &lt; base.stat().st_size &lt;= MAX_BYTES or not 0 &lt; target.stat().st_size &lt;=…? · L137"}
    n14["Propagar excepción · L138"]
    n15["Salida por excepción"]
    n16["Path · L136"]
    n17{"¿version(base_version) &gt;= version(target_version)? · L134"}
    n18["Propagar excepción · L135"]
    n2 --> n1
    n5 --> n2
    n4 --> n5
    n7 --> n4
    n6 -->|Sí| n7
    n6 -->|No| n4
    n8 --> n6
    n9 -->|Sí| n10
    n10 -->|Si continúa| n9
    n9 -->|Fin del bucle| n8
    n11 --> n9
    n3 --> n11
    n12 --> n3
    n14 --> n15
    n13 -->|Sí| n14
    n13 -->|No| n12
    n16 --> n13
    n18 --> n15
    n17 -->|Sí| n18
    n17 -->|No| n16
    n0 --> n17
```

<details>
<summary>Funciones y líneas de referencia</summary>

[version](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L18), [digest_file](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L24), [safe_path](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L29), [zip_files](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L40), [zip_hash](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L55), [windows_patch](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L60), [chunks](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L109), [body_range](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L122), [android_patch](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L133), [apply_android](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L201), [add](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L140), [exact](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/update_deltas.py#L204).

</details>
