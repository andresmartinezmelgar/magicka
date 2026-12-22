# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/test-render-profile.sh](#script-1)
- [scripts/test-rolling-deploy.py](#script-2)
- [scripts/test-series-lobby.sh](#script-3)
- [scripts/test-server-security.py](#script-4)
- [scripts/test-update-deltas.py](#script-5)
- [scripts/test-version-support.ps1](#script-6)

<a id="script-1"></a>

## scripts/test-render-profile.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-render-profile.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-render-profile.sh"]
    n1["Preparar el escenario de render-profile"]
    n2["Ejercitar scripts/check-render-profile.py"]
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

## scripts/test-rolling-deploy.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py).

Pruebas de transición sin Docker, nginx, red ni compilación.

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_new_version_routes_only_after_health_and_drain y 1 más · L45–63"]
    n3["self.subject.run, self.assertLess, self.events.index"]
    n4["test_no_third_container_while_old_has_players y 1 más · L65–75"]
    n5["self.subject.run, self.events.clear, self.assertFalse"]
    n6["test_interrupted_switch_preserves_candidate_that_received_players y 1 más · L77–87"]
    n7["self.subject.recover, self.assertEqual, self.assertFalse"]
    n8["test_private_key_permissions_are_required y 1 más · L89–107"]
    n9["path.chmod, self.assertRaises, RollingDeployment"]
    n10["test_candidate_has_private_port_distinct_journal_and_exact_proxy y 1 más · L122–137"]
    n11["self.candidate_commands, patch, RollingDeployment.candidate"]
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
```

<details>
<summary>Funciones y líneas de referencia</summary>

[write_json](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L12), [setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L17), [lifecycle](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L37), [healthy](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L41), [test_new_version_routes_only_after_health_and_drain](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L45), [test_old_is_kept_for_reconnects_and_pending_receipts](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L53), [test_no_third_container_while_old_has_players](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L65), [test_failed_candidate_never_drains_old_server](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L69), [test_interrupted_switch_preserves_candidate_that_received_players](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L77), [test_interrupted_switch_rolls_back_unused_candidate](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L83), [test_private_key_permissions_are_required](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L89), [test_interrupted_removal_does_not_require_health_of_stopped_instance](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L94), [candidate_commands](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L109), [test_candidate_has_private_port_distinct_journal_and_exact_proxy](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L122), [test_shared_external_journals_are_rejected_before_starting_candidate](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L134), [online_only](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L102), [command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-rolling-deploy.py#L114).

</details>

<a id="script-3"></a>

## scripts/test-series-lobby.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-series-lobby.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-series-lobby.sh"]
    n1["Preparar el escenario de series-lobby"]
    n2["Ejercitar src/Arcana.Server/bin/Release/net10.0/Arcana.Server.dll,…"]
    n3{"¿Se cumplen las comprobaciones del escenario?"}
    n4["Suite superada"]
    n5["Interrumpir o registrar fallo de prueba"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
```

<a id="script-4"></a>

## scripts/test-server-security.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py).

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_signed_tag_and_clean_checkout y 1 más · L36–53"]
    n3["write_text, fetch_release, self.assertEqual"]
    n4["test_unsigned_lightweight_tag y 1 más · L55–65"]
    n5["self.run_cmd, self.assertRaises, verify_tag"]
    n6["test_signed_tag_alias_rejected y 1 más · L67–78"]
    n7["self.run_cmd, self.assertRaises, verify_tag"]
    n8["test_mismatch_version_rejected y 1 más · L80–105"]
    n9["self.run_cmd, self.assertRaises, fetch_release"]
    n10["test_reject_arbitrary_mount_even_readonly y 1 más · L107–115"]
    n11["append, self.assertRaises, validate_compose"]
    n12["test_reject_volume_driver_bind_alias y 1 más · L117–125"]
    n13["self.assertRaises, validate_compose"]
    n14["test_reject_foreign_volume_label y 1 más · L127–138"]
    n15["self.query, self.assertRaises, validate_compose"]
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
    n0 --> n14
    n14 --> n15
    n15 --> n1
```

<details>
<summary>Funciones y líneas de referencia</summary>

[setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L11), [run_cmd](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L33), [test_signed_tag_and_clean_checkout](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L36), [test_builtin_signer_without_extra_local_configuration](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L46), [test_unsigned_lightweight_tag](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L55), [test_untrusted_signature](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L60), [test_signed_tag_alias_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L67), [test_missing_or_writable_keyring_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L72), [test_mismatch_version_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L80), [setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L87), [query](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L98), [test_own_volumes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L104), [test_reject_arbitrary_mount_even_readonly](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L107), [test_reject_docker_socket](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L112), [test_reject_volume_driver_bind_alias](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L117), [test_reject_privileged](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L122), [test_reject_foreign_volume_label](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L127), [test_reject_unexpected_template](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L135), [foreign](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-server-security.py#L128).

</details>

<a id="script-5"></a>

## scripts/test-update-deltas.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py).

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_android_exact_reconstruction_after_offsets_and_insertions · L63–68"]
    n3["apply_android, self.assertEqual, output.read_bytes"]
    n4["test_android_changed_base_is_rejected · L70–75"]
    n5["base.open, stream.seek, stream.write"]
    n6["test_android_wrong_versions_and_truncation_are_rejected · L77–83"]
    n7["self.assertRaises, apply_android, patch.write_bytes"]
    n8["test_windows_does_not_download_unchanged_runtime · L85–93"]
    n9["zipfile.ZipFile, self.assertNotIn, patch.namelist"]
    n10["test_unsafe_paths_and_wrong_direction_are_rejected · L95–101"]
    n11["self.subTest, self.assertRaises, safe_path"]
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
```

<details>
<summary>Funciones y líneas de referencia</summary>

[archive](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L14), [manifest](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L20), [fixtures](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L25), [setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L55), [tearDown](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L60), [test_android_exact_reconstruction_after_offsets_and_insertions](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L63), [test_android_changed_base_is_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L70), [test_android_wrong_versions_and_truncation_are_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L77), [test_windows_does_not_download_unchanged_runtime](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L85), [test_unsafe_paths_and_wrong_direction_are_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-update-deltas.py#L95).

</details>

<a id="script-6"></a>

## scripts/test-version-support.ps1

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.ps1).

```mermaid
flowchart TD
    n0["Ejecutar test-version-support.ps1"]
    n1["Preparar el escenario de version-support"]
    n2["Ejercitar version-support.ps1"]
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

[Assert](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.ps1#L7), [Set-TestVersion](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.ps1#L8), [Reject](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-version-support.ps1#L12).

</details>
