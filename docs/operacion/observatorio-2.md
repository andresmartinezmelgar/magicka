# Observatorio · fichas de scripts

[Volver al índice](catalogo.md)

- [dashboard/web/public-data.mjs](#script-1)
- [dashboard/web/record-order.mjs](#script-2)
- [dashboard/web/report-validation.mjs](#script-3)
- [dashboard/web/schema.mjs](#script-4)
- [dashboard/web/selection-view.mjs](#script-5)
- [dashboard/web/telemetry.mjs](#script-6)

<a id="script-1"></a>

## dashboard/web/public-data.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/public-data.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de public-data.mjs"]
    n1["defaultApiRoot · L2"]
    n2["Invoca includes, fetchImpl, Error"]
    n3["createPublicSource · L17"]
    n4["stop · L20"]
    n5["Invoca clearTimer, abort, removeEventListener"]
    n6["subscribe · L25"]
    n7["Invoca stop"]
    n8["read · L29"]
    n9["Invoca fetchImpl, Error, response.text"]
    n10["poll · L50"]
    n11["Invoca active, clearTimer, AbortController"]
    n12["friendlyError · L97"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n0 --> n4
    n4 --> n5
    n0 --> n6
    n6 --> n7
    n0 --> n8
    n8 --> n9
    n0 --> n10
    n10 --> n11
    n0 --> n12
```

<details>
<summary>Funciones y líneas de referencia</summary>

[defaultApiRoot](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/public-data.mjs#L2), [createPublicSource](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/public-data.mjs#L17), [stop](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/public-data.mjs#L20), [subscribe](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/public-data.mjs#L25), [read](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/public-data.mjs#L29), [poll](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/public-data.mjs#L50), [friendlyError](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/public-data.mjs#L97).

</details>

<a id="script-2"></a>

## dashboard/web/record-order.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/record-order.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de record-order.mjs"]
    n1["isNewer · L2"]
    n2["Invoca STATUSES.indexOf, every, rank"]
    n0 --> n1
    n1 --> n2
```

<details>
<summary>Funciones y líneas de referencia</summary>

[isNewer](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/record-order.mjs#L2).

</details>

<a id="script-3"></a>

## dashboard/web/report-validation.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de report-validation.mjs"]
    n1["validSelection · L7"]
    n2["Invoca Object.keys, every, SELECTION_FIELDS.includes"]
    n3["validGear · L13"]
    n4["Invoca Array.isArray, Set, Object.keys"]
    n5["validTuning · L24"]
    n6["Invoca Object.keys, every, includes"]
    n7["validPerformance · L28"]
    n8["Invoca includes, every, boundedInt"]
    n9["validDay · L35"]
    n10["Invoca Number.isFinite, Date.parse, Date"]
    n11["validKey · L36"]
    n12["Invoca Math.floor, includes, group.endsWith"]
    n13["parseReport · L48"]
    n14["Invoca JSON.parse, run, Number.isSafeInteger"]
    n15["parseTelemetry · L77"]
    n16["Invoca JSON.parse, run, validDay"]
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

<details>
<summary>Funciones y líneas de referencia</summary>

[validSelection](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs#L7), [validGear](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs#L13), [validTuning](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs#L24), [validPerformance](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs#L28), [validDay](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs#L35), [validKey](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs#L36), [parseReport](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs#L48), [parseTelemetry](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/report-validation.mjs#L77).

</details>

<a id="script-4"></a>

## dashboard/web/schema.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/schema.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de schema.mjs"]
    n1["Evaluar schema.mjs"]
    n2["Operaciones del módulo: export"]
    n0 --> n1
    n1 --> n2
```

<a id="script-5"></a>

## dashboard/web/selection-view.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/selection-view.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de selection-view.mjs"]
    n1["selectionTime · L6"]
    n2["Invoca Math.round, fmt, Math.floor"]
    n3["selectionDetails · L13"]
    n4["Invoca hasSelectionData, selectionTime, fmt"]
    n5["playerSelection · L19"]
    n6["Invoca selectionUsage, hasSelectionData, selectionTime"]
    n7["selectionCsv · L25"]
    n8["Invoca selectionUsage, hasSelectionData"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
    n0 --> n5
    n5 --> n6
    n0 --> n7
    n7 --> n8
```

<details>
<summary>Funciones y líneas de referencia</summary>

[selectionTime](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/selection-view.mjs#L6), [selectionDetails](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/selection-view.mjs#L13), [playerSelection](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/selection-view.mjs#L19), [selectionCsv](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/selection-view.mjs#L25).

</details>

<a id="script-6"></a>

## dashboard/web/telemetry.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/telemetry.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de telemetry.mjs"]
    n1["indexLiveStreams · L5"]
    n2["Invoca parseTelemetry, streams.push, Map"]
    n3["projectLiveRuns · L10"]
    n4["Invoca Date.now, indexed.runs.map, sort"]
    n5["liveRuns · L14"]
    n6["Invoca Date.now, projectLiveRuns, indexLiveStreams"]
    n7["pingSummary · L18"]
    n8["Invoca Map, latest.get, latest.set"]
    n9["playersRanking · L21"]
    n10["Invoca p.health.reduce, p.shield.reduce, rows.push"]
    n11["matchPlayers · L35"]
    n12["Invoca report.participants.filter, map, sort"]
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

[indexLiveStreams](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/telemetry.mjs#L5), [projectLiveRuns](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/telemetry.mjs#L10), [liveRuns](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/telemetry.mjs#L14), [pingSummary](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/telemetry.mjs#L18), [playersRanking](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/telemetry.mjs#L21), [matchPlayers](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/telemetry.mjs#L35).

</details>
