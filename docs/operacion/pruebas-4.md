# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/check-worn-gear.gd](#script-1)
- [scripts/test-accounts.sh](#script-2)
- [scripts/test-android-build-output.sh](#script-3)
- [scripts/test-android-session-policy.sh](#script-4)
- [scripts/test-android-update-policy.sh](#script-5)
- [scripts/test-android.sh](#script-6)

<a id="script-1"></a>

## scripts/check-worn-gear.gd

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-worn-gear.gd).

```mermaid
flowchart TD
    n0["Casos registrados en check-worn-gear.gd"]
    n1["check · L10"]
    n2["Invoca push_error"]
    n3["covered · L17"]
    n4["Invoca Rect2i, image.get_size, has_point"]
    n5["_mounts · L22"]
    n6["Invoca Weapons.form, Vector2i, w.tips"]
    n7["_grip · L40"]
    n8["Invoca Vector4i, w._part, w.compose"]
    n9["_casting · L98"]
    n10["Invoca range, Vector4i, else"]
    n11["_initialize · L113"]
    n12["Invoca w.setup, push_error, quit"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
    n0 --> n5
    n5 --> n6
    n0 --> n7
    n7 --> n8
    n0 --> n9
    n9 --> n10
    n0 --> n11
    n11 --> n12
```

<details>
<summary>Funciones y líneas de referencia</summary>

[check](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-worn-gear.gd#L10), [covered](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-worn-gear.gd#L17), [_mounts](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-worn-gear.gd#L22), [_grip](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-worn-gear.gd#L40), [_casting](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-worn-gear.gd#L98), [_initialize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-worn-gear.gd#L113).

</details>

<a id="script-2"></a>

## scripts/test-accounts.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-accounts.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-accounts.sh"]
    n1["Preparar el escenario de accounts"]
    n2["Ejercitar dotnet, java, python3"]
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

[cleanup](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-accounts.sh#L6).

</details>

<a id="script-3"></a>

## scripts/test-android-build-output.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-android-build-output.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-android-build-output.sh"]
    n1["Preparar el escenario de android-build-output"]
    n2["Ejercitar root/scripts/tool-support.sh, root/scripts/package-android.sh,…"]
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

## scripts/test-android-session-policy.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-android-session-policy.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-android-session-policy.sh"]
    n1["Preparar el escenario de android-session-policy"]
    n2["Ejercitar java"]
    n3{"¿Se cumplen las comprobaciones del escenario?"}
    n4["Suite superada"]
    n5["Interrumpir o registrar fallo de prueba"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
```

<a id="script-5"></a>

## scripts/test-android-update-policy.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-android-update-policy.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-android-update-policy.sh"]
    n1["Preparar el escenario de android-update-policy"]
    n2["Ejercitar java"]
    n3{"¿Se cumplen las comprobaciones del escenario?"}
    n4["Suite superada"]
    n5["Interrumpir o registrar fallo de prueba"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
```

<a id="script-6"></a>

## scripts/test-android.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-android.sh).

```mermaid
flowchart TD
    n0["Ejecutar test-android.sh"]
    n1["Preparar el escenario de android"]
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

<details>
<summary>Funciones y líneas de referencia</summary>

[start_app](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/test-android.sh#L47).

</details>
