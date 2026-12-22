# Flujos del servidor instalado · magicka

[Volver a la cronología](README.md) · [Catálogo de scripts](catalogo.md)

- [Punto de entrada · update.py](#flujo-1)
- [Identificación de la publicación · server_release.py](#flujo-2)
- [Relevo de generaciones · rolling_deploy.py](#flujo-3)
- [Camino alternativo de instancia única · Updater.run](#flujo-4)

<a id="flujo-1"></a>

## Punto de entrada · update.py

Cada media hora systemd arranca este archivo con el argumento run. El nombre en el repositorio es raspberry-auto-update.py. [Ver fuente](https://github.com/andresmartinezmelgar/magicka/blob/ac7d028/scripts/raspberry-auto-update.py).

```mermaid
flowchart TD
    n0["Activación del temporizador"]
    n1["Validar argumentos y permisos"]
    n2{"¿Modo instalación?"}
    n3["Instalar archivos, unidad y timer"]
    n4["Crear directorio de estado y tomar bloqueo sin espera"]
    n5{"¿Otro intento tiene el bloqueo?"}
    n6["Salir indicando actualización en curso"]
    n7["Leer configuración y solicitar última publicación"]
    n8["Validarla con server_release.stable_tag"]
    n9{"¿Está configurado el proxy progresivo?"}
    n10["Delegar en RollingDeployment.run"]
    n11["Ruta de sustitución de instancia única"]
    n12["Salir y dejar resultado en el diario"]
    n0 --> n1
    n1 --> n2
    n2 -->|Sí| n3
    n2 -->|run| n4
    n4 --> n5
    n5 -->|Sí| n6
    n5 -->|No| n7
    n7 --> n8
    n8 --> n9
    n9 -->|Sí| n10
    n9 -->|No| n11
    n10 --> n12
    n11 --> n12
```

<a id="flujo-2"></a>

## Identificación de la publicación · server_release.py

Módulo importado por el actualizador. Una publicación inválida interrumpe el intento antes de construir imágenes. [Ver fuente](https://github.com/andresmartinezmelgar/magicka/blob/ac7d028/scripts/server_release.py).

```mermaid
flowchart TD
    n0["Recibir metadatos de la publicación"]
    n1{"¿Está publicada y marcada como estable?"}
    n2["Leer tag_name y validar v seguida de tres números"]
    n3{"¿Cumple el formato?"}
    n4["Devolver etiqueta estable"]
    n5["Rechazar mediante excepción"]
    n6["Para comparar versiones normalizar prefijo y convertir los tres componentes a enteros"]
    n0 --> n1
    n1 -->|Sí| n2
    n1 -->|No| n5
    n2 --> n3
    n3 -->|Sí| n4
    n3 -->|No| n5
    n4 -->|Cuando se comparan| n6
```

<a id="flujo-3"></a>

## Relevo de generaciones · rolling_deploy.py

Es la rama observada en el diario. El estado persistido permite retomar un cambio interrumpido en la siguiente activación. [Ver fuente](https://github.com/andresmartinezmelgar/magicka/blob/ac7d028/scripts/rolling_deploy.py).

```mermaid
flowchart TD
    n0["Leer estado y validar configuración"]
    n1{"¿Hay estado anterior?"}
    n2["Recuperar transacción pendiente y revisar generaciones en retirada"]
    n3["Descubrir contenedor inicial y comprobar salud y ciclo de vida"]
    n4{"¿Versión estable posterior a la activa?"}
    n5["Finalizar sin novedades"]
    n6{"¿Queda una generación retirándose?"}
    n7["Aplazar nuevo despliegue"]
    n8["Descargar fuente del tag y construir imagen"]
    n9["Crear candidata y persistir fase preparada"]
    n10["Verificar salud, versión y ciclo de vida"]
    n11["Persistir fase de cambio y poner la antigua en drenaje"]
    n12["Cambiar rutas, validar nginx y recargar"]
    n13["Guardar nueva activa y antigua en retirada"]
    n14{"¿Quedan conexiones, reservas o entregas?"}
    n15["Conservar rutas para reconexiones"]
    n16["Retirar ruta, persistir intención y retirar instancia"]
    n17["Ante fallo conservar estado para recuperación"]
    n0 --> n1
    n1 -->|Sí| n2
    n1 -->|No| n3
    n2 --> n4
    n3 -->|Inicial activa| n4
    n4 -->|No| n5
    n4 -->|Sí| n6
    n6 -->|Sí| n7
    n6 -->|No| n8
    n8 --> n9
    n9 --> n10
    n10 -->|Correcto| n11
    n10 -->|Error| n17
    n11 --> n12
    n12 -->|Correcto| n13
    n12 -->|Error| n17
    n13 --> n14
    n14 -->|Sí| n15
    n14 -->|No| n16
```

<a id="flujo-4"></a>

## Camino alternativo de instancia única · Updater.run

La implementación también admite un despliegue sin proxy progresivo. Este camino ayuda a interpretar instalaciones que usan el mismo script con otra configuración. [Ver fuente](https://github.com/andresmartinezmelgar/magicka/blob/ac7d028/scripts/raspberry-auto-update.py).

```mermaid
flowchart TD
    n0["Consultar contenedor actual"]
    n1{"¿Activo y sano?"}
    n2["Mantener detenido o interrumpir por salud incoherente"]
    n3["Consultar versión y ocupación"]
    n4{"¿Versión posterior y sin jugadores humanos?"}
    n5["Salir sin cambio o aplazar"]
    n6["Construir candidata mientras continúa el servidor"]
    n7["Volver a comprobar identidad y ocupación"]
    n8["Guardar imagen anterior y arrancar candidata"]
    n9{"¿Salud y versión correctas?"}
    n10["Registrar versión aplicada"]
    n11["Restaurar imagen anterior, comprobar salud y comunicar fallo"]
    n0 --> n1
    n1 -->|No| n2
    n1 -->|Sí| n3
    n3 --> n4
    n4 -->|No| n5
    n4 -->|Sí| n6
    n6 --> n7
    n7 -->|Cambió| n5
    n7 -->|Apto| n8
    n8 --> n9
    n9 -->|Sí| n10
    n9 -->|No| n11
```
