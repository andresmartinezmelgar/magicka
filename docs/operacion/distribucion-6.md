# Distribucion · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/version-support.py](#script-1)
- [scripts/write-update-manifest.ps1](#script-2)

<a id="script-1"></a>

## scripts/version-support.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.py).

Deriva los metadatos de exportacion de VERSION, sin dependencias externas.

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L41"]
    n1["Fin de esta ruta"]
    n2{"¿sys.argv[1] == &#x27;check&#x27;? · L59"}
    n3["print · L62"]
    n4{"¿original != updated? · L60"}
    n5["sys.exit · L61"]
    n6["Abrir contexto de path.open · L64"]
    n7["stream.write · L65"]
    n8["update_presets · L58"]
    n9["Abrir contexto de path.open · L56"]
    n10["stream.read · L57"]
    n11["Asignar path · L55"]
    n12{"¿manifest.exists()? · L50"}
    n13{"¿sys.argv[1] == &#x27;sync&#x27;? · L53"}
    n14["manifest.write_text, json.dumps · L54"]
    n15{"¿sys.argv[1] == &#x27;check&#x27; and json.loads(manifest.read_text()) != {&#x27;version&#x27;:…? · L51"}
    n16["sys.exit · L52"]
    n17["Asignar manifest · L49"]
    n18{"¿sys.argv[1] == &#x27;info&#x27;? · L46"}
    n19["Devolver control · L48"]
    n20["print · L47"]
    n21["parse_version, read_text · L44–45"]
    n22{"¿len(sys.argv) != 3 or sys.argv[1] not in (&#x27;info&#x27;, &#x27;sync&#x27;, &#x27;check&#x27;)? · L42"}
    n23["sys.exit · L43"]
    n3 --> n1
    n5 --> n3
    n4 -->|Sí| n5
    n4 -->|No| n3
    n2 -->|Sí| n4
    n7 --> n1
    n6 --> n7
    n2 -->|No| n6
    n8 --> n2
    n10 --> n8
    n9 --> n10
    n11 --> n9
    n14 --> n11
    n13 -->|Sí| n14
    n13 -->|No| n11
    n16 --> n13
    n15 -->|Sí| n16
    n15 -->|No| n13
    n12 -->|Sí| n15
    n12 -->|No| n11
    n17 --> n12
    n19 --> n1
    n20 --> n19
    n18 -->|Sí| n20
    n18 -->|No| n17
    n21 --> n18
    n23 --> n21
    n22 -->|Sí| n23
    n22 -->|No| n21
    n0 --> n22
```

<details>
<summary>Funciones y líneas de referencia</summary>

[parse_version](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.py#L9), [update_presets](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.py#L22), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.py#L41).

</details>

<a id="script-2"></a>

## scripts/write-update-manifest.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/write-update-manifest.ps1).

```mermaid
flowchart TD
    n0["Recibir artefactos de actualización"]
    n1["Recopilar versión y metadatos de archivos"]
    n2["Escribir manifiesto para distribución"]
    n0 --> n1
    n1 --> n2
```
