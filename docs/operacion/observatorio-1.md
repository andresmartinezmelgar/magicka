# Observatorio · fichas de scripts

[Volver al índice](catalogo.md)

- [dashboard/web/app.mjs](#script-1)
- [dashboard/web/csv-export.mjs](#script-2)
- [dashboard/web/data-view.mjs](#script-3)
- [dashboard/web/format.mjs](#script-4)
- [dashboard/web/match-detail.mjs](#script-5)
- [dashboard/web/model.mjs](#script-6)

<a id="script-1"></a>

## dashboard/web/app.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de app.mjs"]
    n1["persist · L18"]
    n2["Invoca sessionStorage.setItem, JSON.stringify, dashboardData.read"]
    n3["normalize · L21"]
    n4["render · L22"]
    n5["Invoca normalize, persist, data"]
    n6["setView · L56"]
    n7["Invoca Object.hasOwn, history.replaceState, render"]
    n8["showSettings · L57"]
    n9["Invoca $, showModal"]
    n10["connect · L58"]
    n11["Invoca dashboardData.reset, Object.assign, render"]
    n12["changeRange · L103"]
    n13["Invoca dayRange, $, Date.parse"]
    n14["showDetail · L106"]
    n15["Invoca data, d.reports.find, renderDetail"]
    n16["renderDetail · L114"]
    n17["Invoca $, renderMatchDetail, focus"]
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
    n12 --> n13
    n0 --> n14
    n14 --> n15
    n0 --> n16
    n16 --> n17
```

<details>
<summary>Funciones y líneas de referencia</summary>

[persist](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L18), [normalize](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L21), [render](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L22), [setView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L56), [showSettings](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L57), [connect](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L58), [changeRange](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L103), [showDetail](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L106), [renderDetail](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L114), [showMore](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L126), [exportCsv](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L135), [checkVersion](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/app.mjs#L162).

</details>

<a id="script-2"></a>

## dashboard/web/csv-export.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/csv-export.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de csv-export.mjs"]
    n1["exportRows · L4"]
    n2["Invoca d.sessions.filter, playersRanking, map"]
    n0 --> n1
    n1 --> n2
```

<details>
<summary>Funciones y líneas de referencia</summary>

[exportRows](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/csv-export.mjs#L4).

</details>

<a id="script-3"></a>

## dashboard/web/data-view.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/data-view.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de data-view.mjs"]
    n1["createDashboardData · L8"]
    n2["Invoca deduplicate, indexLiveStreams"]
    n3["setHistory · L13"]
    n4["Invoca deduplicate, parsed.reports.map"]
    n5["setTelemetry · L22"]
    n6["Invoca indexLiveStreams"]
    n7["read · L28"]
    n8["Invoca Date.now, sameKey, filterReports"]
    n9["reset · L52"]
    n10["Invoca setHistory, setTelemetry"]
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

<details>
<summary>Funciones y líneas de referencia</summary>

[createDashboardData](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/data-view.mjs#L8), [setHistory](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/data-view.mjs#L13), [setTelemetry](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/data-view.mjs#L22), [read](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/data-view.mjs#L28), [reset](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/data-view.mjs#L52).

</details>

<a id="script-4"></a>

## dashboard/web/format.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/format.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de format.mjs"]
    n1["numberFormatter · L3"]
    n2["Invoca Intl.NumberFormat, numberFormats.has, numberFormats.set"]
    n3["csvCell · L17"]
    n4["Invoca String, text.replace"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
```

<details>
<summary>Funciones y líneas de referencia</summary>

[numberFormatter](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/format.mjs#L3), [csvCell](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/format.mjs#L17).

</details>

<a id="script-5"></a>

## dashboard/web/match-detail.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de match-detail.mjs"]
    n1["combatGroups · L28"]
    n2["Invoca groupsFor, keys, filter"]
    n3["matchStreams · L41"]
    n4["Invoca Map, HEADER.every, latest.get"]
    n5["closingSnapshot · L50"]
    n6["Invoca streams.filter, HEADER.every, sort"]
    n7["playerDamage · L54"]
    n8["Invoca groupsFor, playerActors, keys"]
    n9["summary · L61"]
    n10["Invoca playerActors, playerDamage, sum"]
    n11["playersView · L77"]
    n12["Invoca detailSection, missing, players.map"]
    n13["combatView · L86"]
    n14["Invoca combatGroups, groupsFor, ELEMENTS.map"]
    n15["progressView · L107"]
    n16["Invoca filter, total, map"]
    n17["performanceView · L119"]
    n18["Invoca matchStreams, pingSummary, flatMap"]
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

[combatGroups](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L28), [matchStreams](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L41), [closingSnapshot](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L50), [playerDamage](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L54), [summary](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L61), [playersView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L77), [combatView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L86), [progressView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L107), [performanceView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L119), [renderMatchDetail](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/match-detail.mjs#L131).

</details>

<a id="script-6"></a>

## dashboard/web/model.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/model.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de model.mjs"]
    n1["selectionUsage · L8"]
    n2["Invoca metric"]
    n3["selectionSummary · L21"]
    n4["Invoca selectionUsage, Date, now.toISOString"]
    n5["dayRange · L32"]
    n6["Invoca Date, utcDay, d.setUTCDate"]
    n7["deduplicate · L33"]
    n8["Invoca Map, parseReport, map.get"]
    n9["metric · L35"]
    n10["Invoca metricIndexes.get, Map, r.metrics.map"]
    n11["filterReports · L36"]
    n12["Invoca reports.filter"]
    n13["aggregate · L37"]
    n14["Invoca ELEMENTS.map, ATTACKS.map, Map"]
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
```

<details>
<summary>Funciones y líneas de referencia</summary>

[selectionUsage](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/model.mjs#L8), [selectionSummary](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/model.mjs#L21), [dayRange](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/model.mjs#L32), [deduplicate](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/model.mjs#L33), [metric](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/model.mjs#L35), [filterReports](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/model.mjs#L36), [aggregate](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/model.mjs#L37).

</details>
