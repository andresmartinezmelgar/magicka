# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/test-version-support.py](#script-1)
- [scripts/test-windows-rar.py](#script-2)
- [scripts/test-windows-update.ps1](#script-3)
- [tests/firebase-rules/verify-dashboard.cjs](#script-4)
- [tests/firebase-rules/verify.cjs](#script-5)

<a id="script-1"></a>

## scripts/test-version-support.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py).

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_stale_presets_and_next_version y 1 más · L20–33"]
    n3["support.update_presets, support.parse_version, self.assertIn"]
    n4["test_increasing_code_and_limits y 1 más · L35–44"]
    n5["support.parse_version, self.assertEqual, self.subTest"]
    n6["test_missing_or_duplicate_metadata y 1 más · L46–80"]
    n7["re.sub, re.escape, self.subTest"]
    n8["test_msbuild_reads_version_from_file y 1 más · L83–112"]
    n9["unittest.skipUnless, os.environ.get, shutil.which"]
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
```

<details>
<summary>Funciones y líneas de referencia</summary>

[setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L17), [test_stale_presets_and_next_version](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L20), [test_idempotence_and_crlf](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L28), [test_increasing_code_and_limits](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L35), [test_invalid_versions](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L41), [test_missing_or_duplicate_metadata](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L46), [test_cli_sync_preserves_other_files_and_check_rejects_stale](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L54), [test_msbuild_reads_version_from_file](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L83), [test_powershell_matches_python](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.py#L96).

</details>

<a id="script-2"></a>

## scripts/test-windows-rar.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-rar.py).

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_real_archive_round_trip · L32–35"]
    n3["self.fixture, packager.package, self.assertEqual"]
    n4["test_rejects_unsafe_paths_and_preserves_existing_output · L37–44"]
    n5["self.subTest, self.fixture, self.output.write_bytes"]
    n6["test_rejects_incomplete_package · L46–49"]
    n7["zipfile.ZipFile, archive.writestr, self.assertRaises"]
    n8["test_rejects_corrupt_zip · L51–57"]
    n9["self.fixture, bytearray, self.source.read_bytes"]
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
```

<details>
<summary>Funciones y líneas de referencia</summary>

[setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-rar.py#L16), [tearDown](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-rar.py#L22), [fixture](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-rar.py#L25), [test_real_archive_round_trip](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-rar.py#L32), [test_rejects_unsafe_paths_and_preserves_existing_output](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-rar.py#L37), [test_rejects_incomplete_package](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-rar.py#L46), [test_rejects_corrupt_zip](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-rar.py#L51).

</details>

<a id="script-3"></a>

## scripts/test-windows-update.ps1

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-update.ps1).

```mermaid
flowchart TD
    n0["Ejecutar test-windows-update.ps1"]
    n1["Preparar el escenario de windows-update"]
    n2["Ejercitar Apply-WindowsUpdate.ps1, runtime/Arcana.Client.dll, runtime/coreclr.dll"]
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

[Assert](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-update.ps1#L8), [Text](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-update.ps1#L9), [Fixture](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-update.ps1#L13), [Zip](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-update.ps1#L29), [Run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-update.ps1#L33), [Untouched](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-windows-update.ps1#L41).

</details>

<a id="script-4"></a>

## tests/firebase-rules/verify-dashboard.cjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/tests/firebase-rules/verify-dashboard.cjs).

```mermaid
flowchart TD
    n0["Casos registrados en verify-dashboard.cjs"]
    n1["main · L5"]
    n2["Invoca initializeTestEnvironment, fs.readFileSync, path.resolve"]
    n0 --> n1
    n1 --> n2
```

<details>
<summary>Funciones y líneas de referencia</summary>

[main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/tests/firebase-rules/verify-dashboard.cjs#L5).

</details>

<a id="script-5"></a>

## tests/firebase-rules/verify.cjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/tests/firebase-rules/verify.cjs).

```mermaid
flowchart TD
    n0["Casos registrados en verify.cjs"]
    n1["main · L6"]
    n2["Invoca initializeTestEnvironment, fs.readFileSync, path.resolve"]
    n3["seedDirectory · L21"]
    n4["Invoca env.withSecurityRulesDisabled, setDoc, doc"]
    n5["restHeader · L43"]
    n6["Invoca createMockUserToken, Math.floor, Date.now"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
    n0 --> n5
    n5 --> n6
```

<details>
<summary>Funciones y líneas de referencia</summary>

[main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/tests/firebase-rules/verify.cjs#L6), [seedDirectory](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/tests/firebase-rules/verify.cjs#L21), [restHeader](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/tests/firebase-rules/verify.cjs#L43).

</details>
