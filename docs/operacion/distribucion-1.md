# Distribucion · fichas de scripts

[Volver al índice](catalogo.md)

- [Compilar-APK.cmd](#script-1)
- [Compilar-Juego.cmd](#script-2)
- [scripts/Apply-WindowsUpdate.ps1](#script-3)
- [scripts/Configurar-LAN.ps1](#script-4)
- [scripts/android-tools-support.ps1](#script-5)
- [scripts/auto-compile-apk.ps1](#script-6)

<a id="script-1"></a>

## Compilar-APK.cmd

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/Compilar-APK.cmd).

```mermaid
flowchart TD
    n0["Lanzador de Windows"]
    n1["Localizar script de construcción Android"]
    n2["Invocar auto-compile-apk.ps1"]
    n3["Devolver el resultado al usuario"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-2"></a>

## Compilar-Juego.cmd

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/Compilar-Juego.cmd).

```mermaid
flowchart TD
    n0["Lanzador de Windows"]
    n1["Localizar constructor de escritorio"]
    n2["Invocar auto-compile.ps1"]
    n3["Devolver el resultado al usuario"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-3"></a>

## scripts/Apply-WindowsUpdate.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/Apply-WindowsUpdate.ps1).

```mermaid
flowchart TD
    n0["Leer actualización descargada"]
    n1["Validar paquete, rutas y archivos protegidos"]
    n2["Preparar reemplazos y copias de recuperación"]
    n3["Aplicar el cambio o restaurar ante un fallo"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Safe-RelativePath](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/Apply-WindowsUpdate.ps1#L21), [Check-Destination](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/Apply-WindowsUpdate.ps1#L35), [Protected-Configuration](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/Apply-WindowsUpdate.ps1#L52), [Replace-File](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/Apply-WindowsUpdate.ps1#L58).

</details>

<a id="script-4"></a>

## scripts/Configurar-LAN.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/Configurar-LAN.ps1).

```mermaid
flowchart TD
    n0["Abrir preparación LAN"]
    n1["Determinar puertos y permisos necesarios"]
    n2["Configurar reglas de red de Windows para el juego"]
    n3["Informar del resultado de la configuración"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<a id="script-5"></a>

## scripts/android-tools-support.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/android-tools-support.ps1).

```mermaid
flowchart TD
    n0["Constructor solicita soporte Android"]
    n1["Localizar herramientas SDK y gestor de paquetes"]
    n2["Comprobar herramientas y licencias"]
    n3["Devolver entorno válido o error al constructor"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Assert-AndroidSdkLicenses](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/android-tools-support.ps1#L3), [Get-AndroidSdkManagerCommand](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/android-tools-support.ps1#L13), [Confirm-AndroidSdkLicenses](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/android-tools-support.ps1#L30), [Test-AndroidCommandLineTools](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/android-tools-support.ps1#L85), [Test-AndroidToolsArchive](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/android-tools-support.ps1#L94), [Install-AndroidCommandLineTools](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/android-tools-support.ps1#L108).

</details>

<a id="script-6"></a>

## scripts/auto-compile-apk.ps1

Invocación desde herramientas de instalación, desarrollo o distribución. [Fuente completa](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/auto-compile-apk.ps1).

```mermaid
flowchart TD
    n0["Preparar registro y herramientas"]
    n1["Verificar JDK, SDK y herramientas de construcción"]
    n2["Preparar cliente y exportar Android"]
    n3["Validar archivos resultantes y comunicar ruta o error"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

<details>
<summary>Funciones y líneas de referencia</summary>

[Download-Tool](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/auto-compile-apk.ps1#L40), [Test-Jdk17](https://github.com/andresmartinezmelgar/magicka/blob/93246f53894102c13df7b890d35a7245c68b98af/scripts/auto-compile-apk.ps1#L57).

</details>
