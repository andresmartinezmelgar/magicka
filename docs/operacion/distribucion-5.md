# Distribucion · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/start-firebase-android-tests.ps1](#script-1)
- [scripts/tool-support.ps1](#script-2)
- [scripts/tool-support.sh](#script-3)
- [scripts/verify-build-tool.py](#script-4)
- [scripts/verify-release-tag.py](#script-5)
- [scripts/version-support.ps1](#script-6)

<a id="script-1"></a>

## scripts/start-firebase-android-tests.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/start-firebase-android-tests.ps1).

```mermaid
flowchart TD
    n0["Preparar entorno local y emuladores"]
    n1["Configurar acceso desde Android"]
    n2["Levantar servicio de prueba"]
    n3["Mantenerlo durante la sesión de pruebas"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-2"></a>

## scripts/tool-support.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/tool-support.ps1).

```mermaid
flowchart TD
    n0["Invocar herramienta de construcción"]
    n1["Capturar salida y código final"]
    n2["Clasificar mensajes conocidos y errores reales"]
    n3["Propagar fallo o éxito al llamador"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Test-GodotBuildLog](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/tool-support.ps1#L4), [Invoke-Tool](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/tool-support.ps1#L17).

</details>

<a id="script-3"></a>

## scripts/tool-support.sh

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/tool-support.sh).

```mermaid
flowchart TD
    n0["Ejecutar Godot capturando su registro"]
    n1["Conservar el código de salida"]
    n2["Examinar el registro para detectar fallos de exportación"]
    n3["Devolver resultado de la herramienta y del análisis"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[invoke_godot](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/tool-support.sh#L3).

</details>

<a id="script-4"></a>

## scripts/verify-build-tool.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/verify-build-tool.py).

Comprueba una descarga antes de extraerla o ejecutarla; no usa la red.

El gráfico sigue la entrada verify. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada verify · L9"]
    n1["Fin de esta ruta"]
    n2{"¿actual.lower() != digest.lower()? · L18"}
    n3["Propagar excepción · L19"]
    n4["Salida por excepción"]
    n5["Abrir contexto de path.open · L16"]
    n6["hexdigest, hashlib.file_digest · L17"]
    n7["expected.get · L14–15"]
    n8{"¿not expected? · L12"}
    n9["Propagar excepción · L13"]
    n10["json.loads, read_text, with_name · L10–11"]
    n3 --> n4
    n2 -->|Sí| n3
    n2 -->|No| n1
    n6 --> n2
    n5 --> n6
    n7 --> n5
    n9 --> n4
    n8 -->|Sí| n9
    n8 -->|No| n7
    n10 --> n8
    n0 --> n10
```

<details>
<summary>Funciones y líneas de referencia</summary>

[verify](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/verify-build-tool.py#L9).

</details>

<a id="script-5"></a>

## scripts/verify-release-tag.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/verify-release-tag.py).

El gráfico sigue Ejecución del módulo. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Ejecución del módulo"]
    n1["Fin de esta ruta"]
    n2["print · L14"]
    n3{"¿verify_tag(a.repo, a.tag, a.signers) != a.commit? · L12"}
    n4["Propagar excepción · L13"]
    n5["Salida por excepción"]
    n6["argparse.ArgumentParser, p.add_argument, Path.cwd · L6–11"]
    n2 --> n1
    n4 --> n5
    n3 -->|Sí| n4
    n3 -->|No| n2
    n6 --> n3
    n0 --> n6
```

<a id="script-6"></a>

## scripts/version-support.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.ps1).

```mermaid
flowchart TD
    n0["Localizar versión del proyecto"]
    n1["Preparar o contrastar los metadatos de distribución"]
    n2["Devolver valores de versión al empaquetador"]
    n0 --> n1
    n1 --> n2
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Get-ArcanaBuildVersion](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.ps1#L2), [Update-ArcanaExportVersion](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.ps1#L17), [Assert-ArcanaWindowsVersion](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.ps1#L36), [Assert-ArcanaAndroidVersion](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/version-support.ps1#L43).

</details>
