# Distribucion · fichas de scripts

[Volver al índice](catalogo.md)

- [scripts/profile-android.ps1](#script-1)
- [scripts/release_notes.py](#script-2)
- [scripts/run-client.ps1](#script-3)
- [scripts/run-server.ps1](#script-4)
- [scripts/server_release.py](#script-5)
- [scripts/sign-release-tag.sh](#script-6)

<a id="script-1"></a>

## scripts/profile-android.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/profile-android.ps1).

```mermaid
flowchart TD
    n0["Seleccionar dispositivo por ADB"]
    n1["Recopilar muestras del perfil Android"]
    n2["Agrupar las mediciones"]
    n3["Escribir informe"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-2"></a>

## scripts/release_notes.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/release_notes.py).

Resumen público breve obtenido únicamente de la versión exacta del changelog.

El gráfico sigue la entrada notes. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Entrada notes · L10"]
    n1["Fin de esta ruta"]
    n2["Devolver f&#x27;…{version}…{START}…{summary}…{END}…&#x27; · L17"]
    n3["path.read_text, path.is_file, re.search · L11–16"]
    n2 --> n1
    n3 --> n2
    n0 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[notes](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/release_notes.py#L10).

</details>

<a id="script-3"></a>

## scripts/run-client.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/run-client.ps1).

```mermaid
flowchart TD
    n0["Localizar proyecto cliente"]
    n1["Compilar el proyecto C# de cliente en Debug"]
    n2["Si falla devolver su código de error"]
    n3["Si tiene éxito abrir Godot con el proyecto y devolver su estado"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-4"></a>

## scripts/run-server.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/run-server.ps1).

```mermaid
flowchart TD
    n0["Localizar proyecto de servidor"]
    n1["Preparar variables del lanzador"]
    n2["Ejecutar servidor .NET y devolver su estado"]
    n0 --> n1
    n1 --> n2
```

<a id="script-5"></a>

## scripts/server_release.py

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_release.py).

El gráfico sigue la rutina version. Los bloques agrupados remiten a las líneas de la fuente para consultar sus salidas anticipadas y el detalle interno.

```mermaid
flowchart TD
    n0["Rutina version · L7"]
    n1["Fin de esta ruta"]
    n2["Devolver tuple(map(int, match.groups())) · L11"]
    n3{"¿not match? · L9"}
    n4["Propagar excepción · L10"]
    n5["Salida por excepción"]
    n6["TAG.fullmatch, removeprefix · L8"]
    n2 --> n1
    n4 --> n5
    n3 -->|Sí| n4
    n3 -->|No| n2
    n6 --> n3
    n0 --> n6
```

<details>
<summary>Funciones y líneas de referencia</summary>

[version](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_release.py#L7), [stable_tag](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/server_release.py#L14).

</details>

<a id="script-6"></a>

## scripts/sign-release-tag.sh

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/sign-release-tag.sh).

```mermaid
flowchart TD
    n0["Recibir versión de publicación en el runner"]
    n1["Preparar temporalmente el material de firma autorizado"]
    n2["Crear la etiqueta firmada"]
    n3["Dejar el resultado al flujo de publicación"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```
