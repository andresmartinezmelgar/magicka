# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/test-client-smoke.sh](#script-1)
- [scripts/test-dashboard-windows.ps1](#script-2)
- [scripts/test-delta-install.ps1](#script-3)
- [scripts/test-delta-publisher.py](#script-4)
- [scripts/test-docker-rolling.py](#script-5)
- [scripts/test-docker-server.sh](#script-6)

<a id="script-1"></a>

## scripts/test-client-smoke.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-client-smoke.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-client-smoke.sh"]
    n1["Preparar el escenario de client-smoke"]
    n2["Ejercitar Godot, assertion, godot"]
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

[verify](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-client-smoke.sh#L13).

</details>

<a id="script-2"></a>

## scripts/test-dashboard-windows.ps1

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-dashboard-windows.ps1).

```mermaid
flowchart TD
    n0["Ejecutar test-dashboard-windows.ps1"]
    n1["Preparar el escenario de dashboard-windows"]
    n2["Ejercitar Start-Dashboard.ps1"]
    n3{"¿Se cumplen las comprobaciones del escenario?"}
    n4["Suite superada"]
    n5["Interrumpir o registrar fallo de prueba"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
```

<a id="script-3"></a>

## scripts/test-delta-install.ps1

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-install.ps1).

```mermaid
flowchart TD
    n0["Ejecutar test-delta-install.ps1"]
    n1["Preparar el escenario de delta-install"]
    n2["Ejercitar Apply-WindowsUpdate.ps1, legacy.dll, runtime/coreclr.dll"]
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

[Assert](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-install.ps1#L10), [Install-Fixture](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-install.ps1#L11), [Apply](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-install.ps1#L21), [Check-New](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-install.ps1#L29).

</details>

<a id="script-4"></a>

## scripts/test-delta-publisher.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py).

Regresiones del canal y la identidad de las bases publicadas para los deltas.

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_stable_and_preview_bases_are_isolated · L26–34"]
    n3["release, publisher.eligible_releases, self.assertEqual"]
    n4["test_invalid_unpublished_and_non_older_previews_are_ignored · L36–49"]
    n5["release, self.assertEqual, publisher.eligible_releases"]
    n6["test_latest_build_per_version_and_three_version_limit · L51–58"]
    n7["release, patch.object, publisher.published_bases"]
    n8["test_unavailable_latest_build_can_use_verified_previous_build · L60–66"]
    n9["release, patch.object, publisher.published_bases"]
    n10["test_preview_asset_uses_package_version_and_rejects_tampering · L68–84"]
    n11["release, encode, hexdigest"]
    n12["test_published_preview_builds_verified_patches_and_manifests_for_both_platforms · L86–125"]
    n13["importlib.util.spec_from_file_location, with_name, importlib.util.module_from_spec"]
    n0 --> n2
    n2 --> n3
    n3 --> n1
    n0 --> n4
    n4 --> n5
    n5 --> n1
    n0 --> n6
    n6 --> n7
    n7 --> n1
    n0 --> n8
    n8 --> n9
    n9 --> n1
    n0 --> n10
    n10 --> n11
    n11 --> n1
    n0 --> n12
    n12 --> n13
    n13 --> n1
```

<details>
<summary>Funciones y líneas de referencia</summary>

[release](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py#L20), [test_stable_and_preview_bases_are_isolated](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py#L26), [test_invalid_unpublished_and_non_older_previews_are_ignored](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py#L36), [test_latest_build_per_version_and_three_version_limit](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py#L51), [test_unavailable_latest_build_can_use_verified_previous_build](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py#L60), [test_preview_asset_uses_package_version_and_rejects_tampering](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py#L68), [test_published_preview_builds_verified_patches_and_manifests_for_both_platforms](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py#L86), [response](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-delta-publisher.py#L109).

</details>

<a id="script-5"></a>

## scripts/test-docker-rolling.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-docker-rolling.py).

Verifica NAT, control privado y dos generaciones con una imagen ya compilada.

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L19"]
    n1["Fin de esta ruta"]
    n2["Abrir contexto de tempfile.TemporaryDirectory · L30"]
    n3["Intentar command, json.loads, uuid.uuid4 · L33–103"]
    n4["reversed, subprocess.run · L105–108"]
    n5["root.chmod · L31"]
    n6["Abrir contexto de socket.socket · L28"]
    n7["probe.bind, probe.getsockname · L29"]
    n8["argparse.ArgumentParser, parser.add_argument, parser.parse_args · L20–27"]
    n4 --> n1
    n3 -->|Normal| n4
    n5 --> n3
    n2 --> n5
    n7 --> n2
    n6 --> n7
    n8 --> n6
    n0 --> n8
```

<details>
<summary>Funciones y líneas de referencia</summary>

[command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-docker-rolling.py#L15), [main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-docker-rolling.py#L19).

</details>

<a id="script-6"></a>

## scripts/test-docker-server.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-docker-server.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-docker-server.sh"]
    n1["Preparar el escenario de docker-server"]
    n2["Ejercitar scripts/test-docker-rolling.py"]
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

[cleanup](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-docker-server.sh#L9).

</details>
