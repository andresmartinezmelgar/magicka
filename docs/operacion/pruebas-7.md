# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/test-lan-room-lifecycle.py](#script-1)
- [scripts/test-multiplayer-loading.sh](#script-2)
- [scripts/test-network.sh](#script-3)
- [scripts/test-preview-release.py](#script-4)
- [scripts/test-raspberry-auto-update.py](#script-5)
- [scripts/test-raspberry-generations.py](#script-6)

<a id="script-1"></a>

## scripts/test-lan-room-lifecycle.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-lan-room-lifecycle.py).

E2E HTTP: creación repetida, credenciales, validación y reciclado de salas vacías.

El gráfico sigue la rutina create_when_available. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Rutina create_when_available · L56"]
    n1["Fin de esta ruta"]
    n2["Devolver (code, room) · L64"]
    n3{"¿Otro elemento de range(8)? · L59"}
    n4["create, room.get, time.sleep · L60–63"]
    n2 --> n1
    n3 -->|Sí| n4
    n4 -->|Si continúa| n3
    n3 -->|Fin del bucle| n2
    n0 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[call](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-lan-room-lifecycle.py#L15), [create](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-lan-room-lifecycle.py#L27), [create_when_available](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-lan-room-lifecycle.py#L56).

</details>

<a id="script-2"></a>

## scripts/test-multiplayer-loading.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-multiplayer-loading.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-multiplayer-loading.sh"]
    n1["Preparar el escenario de multiplayer-loading"]
    n2["Ejercitar src/Arcana.Server/bin/Release/net10.0/Arcana.Server.dll"]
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

[cleanup](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-multiplayer-loading.sh#L10), [run_case](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-multiplayer-loading.sh#L18).

</details>

<a id="script-3"></a>

## scripts/test-network.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-network.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-network.sh"]
    n1["Preparar el escenario de network"]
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

## scripts/test-preview-release.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py).

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_signed_packages_keep_their_identity y 1 más · L31–44"]
    n3["self.run_prepare, self.assertEqual, splitlines"]
    n4["test_main_cannot_publish_as_preview y 1 más · L46–58"]
    n5["self.assertRaises, self.run_prepare, write_bytes"]
    n6["test_both_platform_deltas_are_in_combined_checksums y 1 más · L67–83"]
    n7["self.add_delta, self.run_prepare, splitlines"]
    n8["test_unlisted_delta_and_duplicate_manifest_entry_are_rejected y 1 más · L85–108"]
    n9["delta.write_bytes, self.assertRaises, self.run_prepare"]
    n10["test_modified_or_incomplete_rar_is_rejected y 1 más · L110–129"]
    n11["self.add_rar, path.write_bytes, path.read_bytes"]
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

[setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L13), [tearDown](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L25), [run_prepare](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L28), [test_signed_packages_keep_their_identity](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L31), [test_exact_version_notes_and_missing_changelog](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L40), [test_main_cannot_publish_as_preview](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L46), [test_modified_or_unsigned_apk_is_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L50), [add_delta](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L60), [test_both_platform_deltas_are_in_combined_checksums](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L67), [test_changed_or_missing_delta_cannot_be_published](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L76), [test_unlisted_delta_and_duplicate_manifest_entry_are_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L85), [add_rar](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L96), [test_rar_is_included_in_integrity_manifest_and_notes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L104), [test_modified_or_incomplete_rar_is_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L110), [test_wrong_rar_signature_is_rejected_even_with_matching_digest](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-preview-release.py#L124).

</details>

<a id="script-5"></a>

## scripts/test-raspberry-auto-update.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py).

Pruebas sin compilar ni sustituir ningún servidor real.

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_stable_is_built_then_started_and_verified_before_recording y 2 más · L62–80"]
    n3["self.subject.run, self.assertEqual, self.commands.assert_called_once_with"]
    n4["test_applied_version_respects_explicit_manual_rollback y 2 más · L82–100"]
    n5["write_text, json.dumps, self.subject.run"]
    n6["test_busy_server_defers_before_downloading y 2 más · L102–116"]
    n7["self.subject.run, self.assertEqual, self.commands.assert_not_called"]
    n8["test_stopped_server_is_not_restarted y 2 más · L118–135"]
    n9["self.subject.run, self.assertEqual, self.assertRaises"]
    n10["test_release_source_preserves_original_project_configuration_and_volumes y 2 más · L147–171"]
    n11["self.subject.image_command, self.assertEqual, json.loads"]
    n12["test_malformed_occupancy_never_assumes_empty y 2 más · L173–213"]
    n13["patch.object, self.assertRaisesRegex, self.subject.status"]
    n14["test_exact_tag_version_validation_and_preservation_of_original_checkout · L217–255"]
    n15["tempfile.TemporaryDirectory, origin.mkdir, stdout.strip"]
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

[container](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L27), [status](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L30), [fetch_source](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L33), [build](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L37), [start](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L42), [wait_healthy](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L45), [setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L52), [test_stable_is_built_then_started_and_verified_before_recording](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L62), [test_same_release_does_not_build_or_restart](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L71), [test_no_automatic_downgrade_if_latest_is_changed_to_older_release](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L77), [test_applied_version_respects_explicit_manual_rollback](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L82), [test_previews_drafts_and_invalid_tags_are_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L87), [test_github_failure_leaves_server_untouched](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L96), [test_busy_server_defers_before_downloading](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L102), [test_player_joining_during_build_defers_without_stopping](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L107), [test_manual_instance_change_during_build_is_respected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L113), [test_stopped_server_is_not_restarted](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L118), [test_failed_build_leaves_running_server_and_state_untouched](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L123), [test_failed_health_restores_previous_image_without_marking_release_applied](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L130), [setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L139), [test_release_source_preserves_original_project_configuration_and_volumes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L147), [test_replacement_never_deletes_volumes_or_builds](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L157), [test_occupancy_ignores_bots_and_includes_all_rooms](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L166), [test_malformed_occupancy_never_assumes_empty](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L173), [test_http_200_with_old_version_does_not_pass_health](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L180), [test_installer_keeps_actual_compose_project_and_sets_persistent_half_hour_timer](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L185), [test_exact_tag_version_validation_and_preservation_of_original_checkout](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L217), [execute](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L196), [git](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-auto-update.py#L222).

</details>

<a id="script-6"></a>

## scripts/test-raspberry-generations.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py).

Pruebas del supervisor con Docker y red simulados; no compila ni cambia servidores.

Cada rama representa casos que el ejecutor puede seleccionar por separado.

```mermaid
flowchart TD
    n0["El ejecutor selecciona los casos de este archivo"]
    n1["Registrar resultado de cada caso"]
    n2["test_update_keeps_started_games_and_routes_new_ones_to_candidate y 5 más · L97–141"]
    n3["self.update, self.assertNotEqual, self.assertEqual"]
    n4["test_final_result_grace_prevents_early_shutdown y 5 más · L143–182"]
    n5["self.update, update, self.subject.reap"]
    n6["test_another_release_waits_without_a_third_game_container y 5 más · L184–222"]
    n7["self.update, self.subject.events.clear, self.subject.update"]
    n8["test_failure_after_publication_never_destroys_new_games y 5 más · L224–266"]
    n9["real_publish, OSError, self.assertRaises"]
    n10["test_release_check_waits_thirty_minutes_but_cleanup_still_runs y 5 más · L268–299"]
    n11["updater.time.time, self.subject.save, self.subject.run"]
    n12["test_real_admission_is_persisted_before_request_and_checked y 5 más · L301–385"]
    n13["json.loads, read_text, self.assertEqual"]
    n14["test_stopped_compose_container_recovers_gateway_from_network_metadata y 2 más · L387–411"]
    n15["self.subject.node, json.dumps, environment.update"]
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

[lookup](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L35), [lifecycle](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L38), [admission](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L44), [fetch_source](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L48), [build](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L51), [create_node](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L56), [healthy](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L64), [remove](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L69), [publish](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L74), [setUp](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L80), [routes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L90), [update](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L93), [test_update_keeps_started_games_and_routes_new_ones_to_candidate](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L97), [test_signature_and_build_precede_closing_admission](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L108), [test_build_failure_reopens_old_server_and_keeps_games](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L115), [test_unhealthy_candidate_is_removed_without_replacing_old](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L123), [test_reaper_waits_for_active_games_even_if_safe_flag_is_incoherent](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L131), [test_pending_statistics_keep_finished_generation_alive](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L137), [test_final_result_grace_prevents_early_shutdown](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L143), [test_finished_generation_is_stopped_removed_and_unrouted_without_deleting_volumes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L148), [test_reaper_rechecks_occupancy_immediately_before_stopping](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L159), [test_missing_retired_container_is_unrouted_without_touching_other_containers](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L166), [test_foreign_container_with_reused_name_is_never_removed](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L172), [test_ownership_label_is_required_even_when_container_id_matches](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L178), [test_another_release_waits_without_a_third_game_container](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L184), [test_equal_or_older_release_does_not_restart](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L191), [test_recorded_applied_version_prevents_automatic_downgrade_after_manual_rollback](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L196), [test_restart_during_build_reopens_existing_server](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L200), [test_restart_after_create_recovers_candidate_identity_and_promotes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L207), [test_crash_after_switching_private_state_repairs_public_routes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L219), [test_failure_after_publication_never_destroys_new_games](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L224), [test_cleanup_intent_survives_failure_to_remove_staged_candidate](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L234), [test_stopped_active_generation_is_not_started_automatically](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L245), [test_stopped_gateway_is_not_started_automatically](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L251), [test_missing_or_replaced_gateway_is_not_managed](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L255), [test_github_outage_does_not_prevent_retiring_a_finished_generation](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L260), [test_release_check_waits_thirty_minutes_but_cleanup_still_runs](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L268), [test_public_routes_do_not_include_credentials_or_container_configuration](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L273), [test_private_files_are_owner_only_and_proxy_routes_are_readable](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L278), [test_unchanged_routes_are_not_rewritten_every_five_seconds](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L282), [test_corrupt_generation_ids_ports_and_duplicate_nodes_are_rejected](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L286), [test_real_lifecycle_validation_rejects_negative_boolean_and_wrong_instance_counts](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L295), [test_real_admission_is_persisted_before_request_and_checked](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L301), [test_cloned_configuration_preserves_mounts_limits_and_credentials_without_leaking_them_in_arguments](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L312), [test_old_configuration_requires_migration_instead_of_recreating_a_running_server](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L333), [test_result_queues_must_be_on_shared_writable_mounts](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L336), [test_bridge_network_and_private_publication_preserve_docker_dns](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L344), [test_interrupted_initial_setup_is_recovered_without_replacing_first_generation](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L363), [test_stopped_compose_container_recovers_gateway_from_network_metadata](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L387), [test_only_stable_numeric_release_tags_are_accepted](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L403), [test_numeric_version_order_does_not_confuse_patch_nine_and_ten](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L409), [fail_after](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L226), [response](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L303), [command](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L316), [record](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L349), [docker](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L366), [docker](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-raspberry-generations.py#L392).

</details>
