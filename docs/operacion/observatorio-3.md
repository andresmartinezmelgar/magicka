# Observatorio · fichas de scripts

[Volver al índice](catalogo.md)

- [dashboard/web/view-components.mjs](#script-1)
- [dashboard/web/views.mjs](#script-2)
- [dashboard/windows/Install-Dashboard.ps1](#script-3)
- [dashboard/windows/Start-Dashboard.ps1](#script-4)
- [dashboard/windows/Uninstall-Dashboard.ps1](#script-5)
- [dashboard/windows/Update-Dashboard.ps1](#script-6)

<a id="script-1"></a>

## dashboard/web/view-components.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/view-components.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de view-components.mjs"]
    n1["metricNote · L9"]
    n2["Invoca esc"]
    n3["panel · L14"]
    n4["Invoca metricNote, esc"]
    n5["empty · L19"]
    n6["Invoca icon"]
    n0 --> n1
    n1 --> n2
    n0 --> n3
    n3 --> n4
    n0 --> n5
    n5 --> n6
```

<details>
<summary>Funciones y líneas de referencia</summary>

[metricNote](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/view-components.mjs#L9), [panel](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/view-components.mjs#L14), [empty](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/view-components.mjs#L19).

</details>

<a id="script-2"></a>

## dashboard/web/views.mjs

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs).

```mermaid
flowchart TD
    n0["Puntos de entrada y funciones de views.mjs"]
    n1["createDashboardViews · L5"]
    n2["elementBars · L7"]
    n3["Invoca t.elements.filter, includes, Math.max"]
    n4["trend · L8"]
    n5["Invoca Date, utcDay, dt.setUTCDate"]
    n6["leaders · L10"]
    n7["Invoca playersRanking, d.sessions.filter, rows.slice"]
    n8["matchTable · L12"]
    n9["Invoca rowLimit, Inicio, Daño"]
    n10["balance · L14"]
    n11["Invoca panel, periodo, values.map"]
    n12["overview · L16"]
    n13["Invoca pingSummary, d.streams.filter, kpi"]
    n14["liveView · L18"]
    n15["Invoca d.sessions.filter, kpi, fmt"]
    n16["matchesView · L20"]
    n17["Invoca sort, b.day.localeCompare, b.runId.localeCompare"]
    n0 --> n1
    n0 --> n2
    n2 --> n3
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

[createDashboardViews](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L5), [elementBars](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L7), [trend](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L8), [leaders](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L10), [matchTable](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L12), [balance](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L14), [overview](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L16), [liveView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L18), [matchesView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L20), [playersView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L22), [elementsView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L24), [connectionView](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L26), [performancePanel](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L30), [selectionPanel](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/web/views.mjs#L36).

</details>

<a id="script-3"></a>

## dashboard/windows/Install-Dashboard.ps1

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/windows/Install-Dashboard.ps1).

```mermaid
flowchart TD
    n0["Validar checkout y hacer actualización inicial"]
    n1["Preparar tareas del usuario en Windows"]
    n2["Registrar actualización cada 30 minutos y arranque al iniciar sesión"]
    n3["Dejar Observatorio disponible localmente"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-4"></a>

## dashboard/windows/Start-Dashboard.ps1

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/windows/Start-Dashboard.ps1).

```mermaid
flowchart TD
    n0["Comprobar raíz y puerto"]
    n1["Abrir escucha local para el Observatorio"]
    n2["Resolver las peticiones y servir archivos web admitidos"]
    n3["Responder y esperar nueva petición"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-5"></a>

## dashboard/windows/Uninstall-Dashboard.ps1

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/windows/Uninstall-Dashboard.ps1).

```mermaid
flowchart TD
    n0["Iniciar desinstalación del Observatorio en Windows"]
    n1["Localizar las tareas programadas del producto"]
    n2["Retirar sus registros de inicio y actualización"]
    n0 --> n1
    n1 --> n2
```

<a id="script-6"></a>

## dashboard/windows/Update-Dashboard.ps1

Módulo del Observatorio en navegador o herramienta local de Windows, según la plataforma de la fuente. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/windows/Update-Dashboard.ps1).

```mermaid
flowchart TD
    n0["Abrir checkout y registro"]
    n1["Consultar cambios de la rama"]
    n2["Intentar actualización por avance rápido"]
    n3["Registrar actualización o razón para conservar el checkout"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Write-Log](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/windows/Update-Dashboard.ps1#L9), [Invoke-RepoGit](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/dashboard/windows/Update-Dashboard.ps1#L21).

</details>
