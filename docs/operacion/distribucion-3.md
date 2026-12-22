# Distribucion · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/package-android-core.sh](#script-1)
- [scripts/package-android.sh](#script-2)
- [scripts/package-google-play.sh](#script-3)
- [scripts/package-windows-rar.py](#script-4)
- [scripts/package-windows.ps1](#script-5)
- [scripts/prepare-preview-release.py](#script-6)

<a id="script-1"></a>

## scripts/package-android-core.sh

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/package-android-core.sh).

```mermaid
flowchart TD
    n0["Recibir directorio de trabajo bloqueado"]
    n1["Sincronizar versión y preparar SDK"]
    n2["Exportar APK temporal"]
    n3["Validar manifiesto, arquitectura y versión"]
    n4["Publicar APK comprobada"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 --> n4
```

<a id="script-2"></a>

## scripts/package-android.sh

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/package-android.sh).

```mermaid
flowchart TD
    n0["Resolver raíz del proyecto"]
    n1["Pedir bloqueo a build-lock.py"]
    n2["Ejecutar package-android-core.sh con los argumentos"]
    n3["Propagar su resultado"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-3"></a>

## scripts/package-google-play.sh

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/package-google-play.sh).

```mermaid
flowchart TD
    n0["Preparar entorno Android y plantillas"]
    n1["Configurar exportación para Play"]
    n2["Compilar cliente y generar AAB"]
    n3["Validar el paquete generado"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-4"></a>

## scripts/package-windows-rar.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/package-windows-rar.py).

El gráfico sigue la entrada package. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada package · L20"]
    n1["Fin de esta ruta"]
    n2["Abrir contexto de tempfile.TemporaryDirectory · L24"]
    n3["output.parent.mkdir, shutil.copyfile, output.stat · L48–52"]
    n4{"¿hashes(verified) != expected? · L46"}
    n5["ValueError · L47"]
    n6["subprocess.run · L44–45"]
    n7["Abrir contexto de candidate.open · L41"]
    n8["stream.read · L42–43"]
    n9["subprocess.run · L39–40"]
    n10{"¿&#x27;ArcanaArena.exe&#x27; not in expected or &#x27;VERSION.txt&#x27; not in expected? · L37"}
    n11["ValueError · L38"]
    n12["hashes · L36"]
    n13["Abrir contexto de zipfile.ZipFile · L28"]
    n14["archive.infolist, PurePosixPath, path.is_absolute · L29–35"]
    n15["unpacked.mkdir, verified.mkdir · L25–27"]
    n16{"¿source == output or output.suffix.lower() != &#x27;.rar&#x27;? · L22"}
    n17["Propagar excepción · L23"]
    n18["Salida por excepción"]
    n19["source.resolve, output.resolve · L21"]
    n3 --> n1
    n5 --> n3
    n4 -->|Sí| n5
    n4 -->|No| n3
    n6 --> n4
    n8 --> n6
    n7 --> n8
    n9 --> n7
    n11 --> n9
    n10 -->|Sí| n11
    n10 -->|No| n9
    n12 --> n10
    n14 --> n12
    n13 --> n14
    n15 --> n13
    n2 --> n15
    n17 --> n18
    n16 -->|Sí| n17
    n16 -->|No| n2
    n19 --> n16
    n0 --> n19
```

<details>
<summary>Funciones y líneas de referencia</summary>

[hashes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/package-windows-rar.py#L11), [package](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/package-windows-rar.py#L20).

</details>

<a id="script-5"></a>

## scripts/package-windows.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/package-windows.ps1).

```mermaid
flowchart TD
    n0["Preparar cliente y herramientas Godot"]
    n1["Exportar distribución de escritorio"]
    n2["Incorporar archivos y configuración previstos"]
    n3["Validar y entregar paquete Windows"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-6"></a>

## scripts/prepare-preview-release.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/prepare-preview-release.py).

Prepara una publicación de pruebas con los mismos binarios firmados de CI.

El gráfico sigue la entrada prepare. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada prepare · L19"]
    n1["Fin de esta ruta"]
    n2["Devolver metadata · L74"]
    n3["write_text, join, json.dumps · L64–73"]
    n4{"¿has_rar? · L54"}
    n5["checksums.append · L63"]
    n6{"¿rar_manifest.read_text(encoding=&#x27;utf-8-sig&#x27;).strip() != expected? · L61"}
    n7["ValueError · L62"]
    n8["digest · L60"]
    n9["Abrir contexto de rar_path.open · L57"]
    n10["stream.read · L58–59"]
    n11{"¿not rar_path.is_file() or not rar_manifest.is_file()? · L55"}
    n12["ValueError · L56"]
    n13["rar_path.exists, rar_manifest.exists · L51–53"]
    n14{"¿Otro elemento de [(&#x27;Windows-x64&#x27;, &#x27;zip&#x27;), (&#x27;Android-arm64&#x27;, &#x27;apk&#x27;)]? · L31"}
    n15["path.is_file, path.stat, dist.glob · L32–50"]
    n16["Asignar checksums · L30"]
    n17{"¿&#x27;…&#x27; not in signature.splitlines()? · L28"}
    n18["Propagar excepción · L29"]
    n19["Salida por excepción"]
    n20["read_text · L27"]
    n21{"¿not re.fullmatch(&#x27;…&#x27;, commit) or not isinstance(build, int) or (not 1 &lt;=…? · L25"}
    n22["Propagar excepción · L26"]
    n23{"¿branch in (&#x27;main&#x27;, &#x27;refs/heads/main&#x27;) or not 1 &lt;= len(branch) &lt;= 200 or…? · L23"}
    n24["Propagar excepción · L24"]
    n25{"¿not re.fullmatch(&#x27;…&#x27;, version)? · L21"}
    n26["Propagar excepción · L22"]
    n27["strip, read_text · L20"]
    n2 --> n1
    n3 --> n2
    n5 --> n3
    n7 --> n5
    n6 -->|Sí| n7
    n6 -->|No| n5
    n8 --> n6
    n10 --> n8
    n9 --> n10
    n12 --> n9
    n11 -->|Sí| n12
    n11 -->|No| n9
    n4 -->|Sí| n11
    n4 -->|No| n3
    n13 --> n4
    n14 -->|Sí| n15
    n15 -->|Si continúa| n14
    n14 -->|Fin del bucle| n13
    n16 --> n14
    n18 --> n19
    n17 -->|Sí| n18
    n17 -->|No| n16
    n20 --> n17
    n22 --> n19
    n21 -->|Sí| n22
    n21 -->|No| n20
    n24 --> n19
    n23 -->|Sí| n24
    n23 -->|No| n21
    n26 --> n19
    n25 -->|Sí| n26
    n25 -->|No| n23
    n27 --> n25
    n0 --> n27
```

<details>
<summary>Funciones y líneas de referencia</summary>

[digest](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/prepare-preview-release.py#L11), [prepare](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/prepare-preview-release.py#L19).

</details>
