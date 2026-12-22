# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/check-firebase-auth.py](#script-1)
- [scripts/check-flex-menu.gd](#script-2)
- [scripts/check-flex-menu.sh](#script-3)
- [scripts/check-render-profile.py](#script-4)
- [scripts/check-soundtrack.py](#script-5)
- [scripts/check-survival-profile.py](#script-6)

<a id="script-1"></a>

## scripts/check-firebase-auth.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-firebase-auth.py).

El gráfico sigue Ejecución del módulo. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Ejecución del módulo"]
    n1["Fin de esta ruta"]
    n2["print · L37–38"]
    n3{"¿errors? · L35"}
    n4["Propagar excepción · L36"]
    n5["Salida por excepción"]
    n6{"¿Otro elemento de errors? · L33"}
    n7["print · L34"]
    n8{"¿Otro elemento de checks.items()? · L28"}
    n9["read_text, errors.append · L29–32"]
    n10["resolve · L5–27"]
    n2 --> n1
    n4 --> n5
    n3 -->|Sí| n4
    n3 -->|No| n2
    n6 -->|Sí| n7
    n7 -->|Si continúa| n6
    n6 -->|Fin del bucle| n3
    n8 -->|Sí| n9
    n9 -->|Si continúa| n8
    n8 -->|Fin del bucle| n6
    n10 --> n8
    n0 --> n10
```

<a id="script-2"></a>

## scripts/check-flex-menu.gd

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd).

```mermaid
flowchart TD
    n0["Casos registrados en check-flex-menu.gd"]
    n1["_initialize · L19"]
    n2["Invoca _run.call_deferred"]
    n3["_check · L22"]
    n4["Invoca push_error"]
    n5["_settle · L27"]
    n6["Invoca DisplayServer.get_name"]
    n7["_button · L33"]
    n8["Invoca get_node"]
    n9["_test_particles · L36"]
    n10["Invoca frame.get_node, _check, dust.is_processing"]
    n11["_test_restore · L79"]
    n12["Invoca Node.new, root.add_child, Overlays.new"]
    n13["_test_bounds · L110"]
    n14["Invoca Rect2, Vector2, grow"]
    n15["_click · L136"]
    n16["Invoca _button, pressed.clear, InputEventMouseButton.new"]
    n17["_save · L150"]
    n18["Invoca out.is_empty, root.get_texture, get_image"]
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
    n0 --> n13
    n13 --> n14
    n0 --> n15
    n15 --> n16
    n0 --> n17
    n17 --> n18
```

<details>
<summary>Funciones y líneas de referencia</summary>

[_initialize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L19), [_check](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L22), [_settle](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L27), [_button](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L33), [_test_particles](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L36), [_test_restore](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L79), [_test_bounds](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L110), [_click](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L136), [_save](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L150), [_run](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.gd#L158).

</details>

<a id="script-3"></a>

## scripts/check-flex-menu.sh

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-flex-menu.sh).

```mermaid
flowchart TD
    n0["Preparar proyecto de prueba aislado"]
    n1["Cargar escenas del menú con Godot"]
    n2["Ejecutar las comprobaciones gráficas"]
    n3["Informar del resultado al proceso llamador"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-4"></a>

## scripts/check-render-profile.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-render-profile.py).

Valida medidas reales y su procedencia sin imponer un objetivo de FPS a CI.

El gráfico sigue Ejecución del módulo. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Ejecución del módulo"]
    n1["Fin de esta ruta"]
    n2{"¿Otro elemento de sys.argv[1:]? · L7"}
    n3["json.loads, read_text · L8–22"]
    n2 -->|Sí| n3
    n3 -->|Si continúa| n2
    n2 -->|Fin del bucle| n1
    n0 --> n2
```

<a id="script-5"></a>

## scripts/check-soundtrack.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-soundtrack.py).

El gráfico sigue la entrada main. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada main · L11"]
    n1["Fin de esta ruta"]
    n2["float, np.max, np.abs · L36–38"]
    n3{"¿Otro elemento de metadata[&#x27;tracks&#x27;]? · L16"}
    n4["hexdigest, hashlib.sha256, path.read_bytes · L17–34"]
    n5["resolve, json.loads, read_text · L12–15"]
    n2 --> n1
    n3 -->|Sí| n4
    n4 -->|Si continúa| n3
    n3 -->|Fin del bucle| n2
    n5 --> n3
    n0 --> n5
```

<details>
<summary>Funciones y líneas de referencia</summary>

[main](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-soundtrack.py#L11).

</details>

<a id="script-6"></a>

## scripts/check-survival-profile.py

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/check-survival-profile.py).

El gráfico sigue Ejecución del módulo. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Ejecución del módulo"]
    n1["Fin de esta ruta"]
    n2["print · L7–12"]
    n3["Abrir contexto de open · L5"]
    n4["json.load · L6"]
    n2 --> n1
    n4 --> n2
    n3 --> n4
    n0 --> n3
```
