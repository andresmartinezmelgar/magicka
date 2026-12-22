# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/test-build-lock.ps1](#script-1)
- [scripts/test-build-lock.py](#script-2)
- [scripts/test-build-output.ps1](#script-3)
- [scripts/test-build-tool-hashes.py](#script-4)
- [scripts/test-build-tools.ps1](#script-5)
- [scripts/test-client-smoke-rejection.sh](#script-6)

<a id="script-1"></a>

## scripts/test-build-lock.ps1

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-lock.ps1).

```mermaid
flowchart TD
    n0["Ejecutar test-build-lock.ps1"]
    n1["Preparar el escenario de build-lock"]
    n2["Ejercitar build-lock.ps1, build-lock.py, holder.py"]
    n3{"¿Se cumplen las comprobaciones del escenario?"}
    n4["Suite superada"]
    n5["Interrumpir o registrar fallo de prueba"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
```

<a id="script-2"></a>

## scripts/test-build-lock.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-lock.py).

Comprueba exclusión entre procesos y liberación tras éxito, fallo y terminación.

El gráfico sigue la rutina check_available. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Rutina check_available · L24"]
    n1["Fin de esta ruta"]
    n2["subprocess.run, command, result.stderr.decode · L25–26"]
    n2 --> n1
    n0 --> n2
```

<details>
<summary>Funciones y líneas de referencia</summary>

[command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-lock.py#L21), [check_available](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-lock.py#L24).

</details>

<a id="script-3"></a>

## scripts/test-build-output.ps1

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-output.ps1).

```mermaid
flowchart TD
    n0["Ejecutar test-build-output.ps1"]
    n1["Preparar el escenario de build-output"]
    n2["Ejercitar build-support.ps1, data/coreclr.dll, data/Arcana.Client.dll"]
    n3{"¿Se cumplen las comprobaciones del escenario?"}
    n4["Suite superada"]
    n5["Interrumpir o registrar fallo de prueba"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Assert](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-output.ps1#L5).

</details>

<a id="script-4"></a>

## scripts/test-build-tool-hashes.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-tool-hashes.py).

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_corrupt_and_unknown_tools_are_rejected · L12–19"]
    n3["tempfile.TemporaryDirectory, path.write_bytes, hexdigest"]
    n4["test_official_sdk_sha512_is_supported · L21–24"]
    n5["tempfile.TemporaryDirectory, path.write_bytes, module.verify"]
    n0 --> n2
    n2 --> n3
    n3 --> n1
    n0 --> n4
    n4 --> n5
    n5 --> n1
```

<details>
<summary>Funciones y líneas de referencia</summary>

[test_corrupt_and_unknown_tools_are_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-tool-hashes.py#L12), [test_official_sdk_sha512_is_supported](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-tool-hashes.py#L21).

</details>

<a id="script-5"></a>

## scripts/test-build-tools.ps1

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-tools.ps1).

```mermaid
flowchart TD
    n0["Ejecutar test-build-tools.ps1"]
    n1["Preparar el escenario de build-tools"]
    n2["Ejercitar android-tools-support.ps1, tool-support.ps1"]
    n3{"¿Se cumplen las comprobaciones del escenario?"}
    n4["Suite superada"]
    n5["Interrumpir o registrar fallo de prueba"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Assert](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-tools.ps1#L6), [Write-TestArchive](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-build-tools.ps1#L7).

</details>

<a id="script-6"></a>

## scripts/test-client-smoke-rejection.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-client-smoke-rejection.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-client-smoke-rejection.sh"]
    n1["Preparar el escenario de client-smoke-rejection"]
    n2["Ejercitar Godot, godot"]
    n3{"¿Se cumplen las comprobaciones del escenario?"}
    n4["Suite superada"]
    n5["Interrumpir o registrar fallo de prueba"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
```
