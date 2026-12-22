# Pruebas · fichas de scripts

[Volver al índice](catalogo.md)

- [dashboard/tests/app.test.mjs](#script-1)
- [dashboard/tests/browser-responsive.mjs](#script-2)
- [dashboard/tests/data-view.test.mjs](#script-3)
- [dashboard/tests/export.test.mjs](#script-4)
- [dashboard/tests/match-detail.test.mjs](#script-5)
- [dashboard/tests/model.test.mjs](#script-6)

<a id="script-1"></a>

## dashboard/tests/app.test.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/app.test.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en app.test.mjs"]
    n1["la aplicación conecta, filtra, exporta, importa y vuelve al servidor con el nuevo modelo · L3"]
    n2["Invoca async, Map, names.map"]
    n0 --> n1
    n1 --> n2
```

<details>
<summary>Funciones y líneas de referencia</summary>

[showModal](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/app.test.mjs#L13).

</details>

<a id="script-2"></a>

## dashboard/tests/browser-responsive.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/browser-responsive.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en browser-responsive.mjs"]
    n1["Evaluar browser-responsive.mjs"]
    n2["Operaciones del módulo: import, require, document.documentElement, document.querySelector, assert.ok"]
    n0 --> n1
    n1 --> n2
```

<a id="script-3"></a>

## dashboard/tests/data-view.test.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/data-view.test.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en data-view.test.mjs"]
    n1["la vista recalcula los filtros y los bots sin conservar totales de otra selección · L23"]
    n2["Invoca createDashboardData, data.setHistory, report"]
    n3["buscar, paginar y cambiar de pestaña reutiliza la validación y los totales · L39"]
    n4["Invoca createDashboardData, data.setHistory, payload"]
    n5["el reloj sigue caducando el directo aunque el historial no cambie · L56"]
    n6["Invoca createDashboardData, data.setHistory, report"]
    n7["una nueva entrega de la misma fila invalida también el índice de métricas · L67"]
    n8["Invoca report, createDashboardData, filters"]
    n9["errores y revisiones de telemetría no se acumulan al volver a leer · L80"]
    n10["Invoca createDashboardData, session, data.setTelemetry"]
    n11["los filtros de historial y directo conservan sus rangos y estados independientes · L93"]
    n12["Invoca createDashboardData, data.setHistory, report"]
    n13["las seis vistas mantienen los datos compartidos y escapan los nombres de jugadores · L102"]
    n14["Invoca createDashboardData, data.setHistory, report"]
    n15["el panel solo muestra partidas online, también al recibir documentos serializados · L116"]
    n16["Invoca createDashboardData, data.setHistory, report"]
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
```

<a id="script-4"></a>

## dashboard/tests/export.test.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/export.test.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en export.test.mjs"]
    n1["la exportación conserva todas las partidas y el filtro de bots fuera de la paginación · L18"]
    n2["Invoca Array.from, String, exportRows"]
    n3["la exportación de jugadores y conexión respeta cierres y estados seleccionados · L27"]
    n4["Invoca exportRows, assert.deepEqual, rows.slice"]
    n5["CSV conserva UTF-8, delimitadores y líneas sin ejecutar fórmulas de nombres importados · L36"]
    n6["Invoca encodeCsv, SUM, assert.equal"]
    n7["el formato conserva cifras españolas, ausencias y nombres sin HTML ejecutable · L43"]
    n8["Invoca assert.equal, formatNumber, compactNumber"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
    n0 --> n5
    n5 --> n6
    n0 --> n7
    n7 --> n8
```

<a id="script-5"></a>

## dashboard/tests/match-detail.test.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/match-detail.test.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en match-detail.test.mjs"]
    n1["acepta los informes recientes de Supervivencia y los campos públicos del participante · L20"]
    n2["Invoca assert.equal, assert.throws, parseReport"]
    n3["el resumen, los jugadores, el combate y el progreso pertenecen a la partida seleccionada · L28"]
    n4["Invoca renderMatchDetail, assert.match, assert.doesNotMatch"]
    n5["telemetría del cierre y muestras de rendimiento no se cruzan ni duplican · L38"]
    n6["Invoca repeat, assert.deepEqual, matchStreams"]
    n7["los registros antiguos muestran sus totales, sin inventar participantes o telemetría · L48"]
    n8["Invoca parseReport, m, assert.match"]
    n9["el detalle identifica las partidas locales y mantiene las advertencias dentro de la región desplazable · L57"]
    n10["Invoca renderMatchDetail, assert.match, assert.doesNotMatch"]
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
```

<a id="script-6"></a>

## dashboard/tests/model.test.mjs

Ejecutor de pruebas, comprobación explícita o flujo de integración. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/tests/model.test.mjs).

```mermaid
flowchart TD
    n0["Casos registrados en model.test.mjs"]
    n1["7/30 días UTC inclusivos cruzan mes y año · L12"]
    n2["Invoca assert.deepEqual, dayRange, Date"]
    n3["revisiones acumuladas, finalización y cabeceras incompatibles · L13"]
    n4["Invoca assert.equal, isNewer, deduplicate"]
    n5["documentos con payload y métricas dañadas no bloquean el resto · L14"]
    n6["Invoca deduplicate, JSON.stringify, assert.equal"]
    n7["deduplicar antes de sumar evita contar una partida dos veces · L15"]
    n8["Invoca deduplicate, assert.equal, aggregate"]
    n9["proyecciones de daño y exceso no se suman entre sí; bots se filtran · L16"]
    n10["Invoca assert.equal, aggregate"]
    n11["FPS y ping son medias ponderadas, no medias de medias · L17"]
    n12["Invoca assert.equal, aggregate, pingSummary"]
    n13["heartbeat caducado no es partida en directo; varios remitentes no duplican · L18"]
    n14["Invoca liveRuns, assert.equal"]
    n15["nombres iguales son participaciones separadas; no jugadores únicos inventados · L19"]
    n16["Invoca playersRanking, repeat, assert.equal"]
    n17["muestra consistente con IDs únicos y filtros semanales · L20"]
    n18["Invoca repeat, deduplicate, assert.equal"]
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
