# Distribucion · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/auto-compile.ps1](#script-1)
- [scripts/build-lock.ps1](#script-2)
- [scripts/build-lock.py](#script-3)
- [scripts/build-support.ps1](#script-4)
- [scripts/build-tool-hashes.ps1](#script-5)
- [scripts/generate-update-deltas.py](#script-6)

<a id="script-1"></a>

## scripts/auto-compile.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/auto-compile.ps1).

```mermaid
flowchart TD
    n0["Abrir registro de compilación"]
    n1["Resolver herramientas y directorios"]
    n2["Compilar y preparar distribución de escritorio"]
    n3["Validar y publicar paquete o registrar el fallo"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Download-Tool](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/auto-compile.ps1#L21).

</details>

<a id="script-2"></a>

## scripts/build-lock.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-lock.ps1).

```mermaid
flowchart TD
    n0["Constructor solicita acceso"]
    n1["Intentar obtener bloqueo de compilación"]
    n2["Mantenerlo durante el trabajo protegido"]
    n3["Liberar el bloqueo al terminar"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Enter-ArcanaBuildLock](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-lock.ps1#L1), [Exit-ArcanaBuildLock](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-lock.ps1#L17).

</details>

<a id="script-3"></a>

## scripts/build-lock.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-lock.py).

Ejecuta una compilación con el mismo bloqueo de byte que PowerShell/.NET.

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L30"]
    n1["Fin de esta ruta"]
    n2["Intentar lease, subprocess.Popen, child.poll · L34–46"]
    n3["Devolver 75 · L49"]
    n4["print, str · L48"]
    n5{"¿len(sys.argv) &lt; 3? · L31"}
    n6["sys.exit · L32"]
    n2 -->|Normal| n1
    n3 --> n1
    n4 --> n3
    n2 -->|BlockingIOError| n4
    n6 --> n2
    n5 -->|Sí| n6
    n5 -->|No| n2
    n0 --> n5
```

<details>
<summary>Funciones y líneas de referencia</summary>

[lease](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-lock.py#L12), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-lock.py#L30), [forward](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-lock.py#L37).

</details>

<a id="script-4"></a>

## scripts/build-support.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-support.ps1).

```mermaid
flowchart TD
    n0["Recibir paquete de juego preparado"]
    n1["Examinar estructura y archivos esperados"]
    n2["Publicar paquete comprobado en el destino"]
    n3["Comunicar ubicación o error"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Test-GamePackage](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-support.ps1#L2), [Publish-GamePackage](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-support.ps1#L12).

</details>

<a id="script-5"></a>

## scripts/build-tool-hashes.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-tool-hashes.ps1).

```mermaid
flowchart TD
    n0["Seleccionar herramienta configurada"]
    n1["Comparar archivo con el hash esperado"]
    n2["Aceptar herramienta verificada o interrumpir instalación"]
    n0 --> n1
    n1 --> n2
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Assert-ArcanaBuildTool](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-tool-hashes.ps1#L1), [Install-ArcanaDotnetTools](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/build-tool-hashes.ps1#L12).

</details>

<a id="script-6"></a>

## scripts/generate-update-deltas.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-update-deltas.py).

Genera parches contra Releases verificadas; si faltan bases, publica el paquete completo.

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L124"]
    n1["Fin de esta ruta"]
    n2["checksum.write_text, join, hex · L180–182"]
    n3["Abrir contexto de tempfile.TemporaryDirectory · L145"]
    n4{"¿Otro elemento de bases? · L159"}
    n5["generate, output.unlink, apply_android · L160–179"]
    n6{"¿args.base? · L148"}
    n7["version, bases.append · L149–151"]
    n8["json.loads, request, os.environ.get · L153–158"]
    n9["Path · L146–147"]
    n10["Asignar created, reports · L144"]
    n11{"¿Otro elemento de args.output.glob(f&#x27;ArcanaArena-v{args.version}-{suffix}…{patch_extension}&#x27;)? · L142"}
    n12["stale.unlink · L143"]
    n13["args.output.mkdir · L140–141"]
    n14{"¿args.target.name != f&#x27;ArcanaArena-v{args.version}-{suffix}.{extension}&#x27;? · L138"}
    n15["Propagar excepción · L139"]
    n16["Salida por excepción"]
    n17["argparse.ArgumentParser, parser.add_argument, parser.parse_args · L125–137"]
    n2 --> n1
    n4 -->|Sí| n5
    n5 -->|Si continúa| n4
    n4 -->|Fin del bucle| n2
    n7 --> n4
    n6 -->|Sí| n7
    n8 --> n4
    n6 -->|No| n8
    n9 --> n6
    n3 --> n9
    n10 --> n3
    n11 -->|Sí| n12
    n12 -->|Si continúa| n11
    n11 -->|Fin del bucle| n10
    n13 --> n11
    n15 --> n16
    n14 -->|Sí| n15
    n14 -->|No| n13
    n17 --> n14
    n0 --> n17
```

<details>
<summary>Funciones y líneas de referencia</summary>

[request](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-update-deltas.py#L16), [asset_url](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-update-deltas.py#L27), [eligible_releases](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-update-deltas.py#L36), [published_bases](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-update-deltas.py#L70), [download_base](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-update-deltas.py#L88), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/generate-update-deltas.py#L124).

</details>
