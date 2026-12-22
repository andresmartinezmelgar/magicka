# Una semana en magicka

**Del martes 15 al lunes 21 de diciembre de 2026**, siete días civiles completos en Europe/Madrid (CET, UTC+1). Se comparó lo registrado por el servidor con el horario configurado el martes 22. Los contadores son observaciones y el horario describe lo que se espera mientras esa configuración siga activa.

[Diagramas de producción](produccion.md) · [Catálogo de 118 scripts](catalogo.md) · [Descargar cronología completa en CSV](ejecuciones-2026-12-15_a_21.csv)

## Cronología de los siete días

![Cronología horaria del magicka durante los siete días](semana.svg)

[Ampliar la cronología](semana.svg).

«Cambio de versión» cuenta los mensajes de activación de una nueva generación. «Sin novedades» cuenta las comprobaciones que lo indicaron en el diario. El CSV conserva los eventos de la unidad y su hora local.

| Día de diciembre | Inicios | Activaciones correctas | Fallos | Sin novedades | Cambio de versión registrado |
|---|---|---|---|---|---|
| martes 15 | 48 | 48 | 0 | 48 | 0 |
| miércoles 16 | 48 | 47 | 1 | 47 | 0 |
| jueves 17 | 48 | 48 | 0 | 48 | 0 |
| viernes 18 | 48 | 48 | 0 | 48 | 0 |
| sábado 19 | 48 | 48 | 0 | 47 | 1 |
| domingo 20 | 48 | 47 | 1 | 45 | 2 |
| lunes 21 | 48 | 48 | 0 | 45 | 3 |

## Cómo transcurre un día

| Cuándo en Madrid | Quién inicia el trabajo | Qué sucede |
|---|---|---|
| A los minutos 00 y 30 de cada hora, de lunes a domingo | `arcana-server-update.timer` | Activa `arcana-server-update.service` con un retardo aleatorio de hasta 30 s, además de la precisión de systemd. Son 48 citas nominales al día y 336 en siete días de 24 horas. |
| Dentro de cada activación | `update.py run` | Consulta la última publicación estable. En el despliegue progresivo reconcilia el estado guardado y comprueba si alguna generación anterior puede retirarse. |
| Si hay una versión posterior y se puede iniciar el relevo | `rolling_deploy.py` | Prepara una candidata, comprueba su salud y ciclo de vida, cambia la ruta de nginx y mantiene la generación anterior mientras tenga actividad pendiente. |
| Al recibir tráfico | Contenedor del juego y nginx | El servidor mantiene las partidas. Los clientes pueden reconectar a su generación. El Observatorio sirve recursos bajo demanda. |
| Si se perdió una cita con el temporizador parado | `Persistent=true` | Al volver a activarse puede lanzar una comprobación pendiente. Un periodo apagado no equivale a una ejecución registrada en cada media hora. |

### Lo ocurrido durante la semana

Hubo 336 inicios registrados, 334 activaciones completadas y dos fallidas. El diario del actualizador contiene 328 mensajes de «sin novedades» y seis de nueva versión activa: una el sábado 19, dos el domingo 20 y tres el lunes 21. Los dos fallos se registraron el miércoles 16 a las 02:00:35 y el domingo 20 a las 02:00:30. El detalle por fecha y unidad se puede consultar en el CSV.

| Fecha | Hora de Madrid | Evento |
|---|---|---|
| 16/12 | 02:00:35 | Activación fallida |
| 19/12 | 14:33:52 | Nueva generación activa |
| 20/12 | 02:00:30 | Activación fallida |
| 20/12 | 17:02:03 | Nueva generación activa |
| 20/12 | 17:31:49 | Nueva generación activa |
| 21/12 | 02:01:49 | Nueva generación activa |
| 21/12 | 11:02:14 | Nueva generación activa |
| 21/12 | 23:01:58 | Nueva generación activa |

### Qué versión describe cada diagrama

El servicio usa `/usr/local/lib/arcana-server-updater/update.py`. Comparados byte a byte, ese archivo, `rolling_deploy.py` y `server_release.py` coinciden con los de la revisión `ac7d028` del checkout de despliegue. El contenedor de juego observado el 22 de diciembre corresponde a 0.29.88. El actualizador del host y el juego dentro del contenedor pueden tener revisiones diferentes.

La rama documentada del repositorio contiene también `raspberry-generations.py`, `arcana_rolling_update.py` y herramientas de publicación, compilación y prueba. Se describen en el catálogo. El temporizador observado invocaba el actualizador anterior. Una subida de documentación o una ejecución correcta del temporizador por sí sola no acredita una publicación del juego.

El instalador del Observatorio en Windows programa una actualización local cada 30 minutos y el inicio de su servidor local al abrir sesión. Son tareas de cada PC que lo tenga instalado. [Ver el instalador](../../dashboard/windows/Install-Dashboard.ps1).

## Cómo contrastar una ejecución

El CSV contiene 678 eventos ordenados por fecha, con la unidad o contenedor y el resultado. Una fila de inicio y otra de fin suelen pertenecer al mismo intento. Los recuentos se agrupan por la fecha de cada evento. Los hooks invocados dentro de un proceso comparten su ejecución y normalmente carecen de un evento propio de systemd.

Para consultar una jornada en la Raspberry, estas dos órdenes muestran la definición de la unidad y los eventos del día en la zona horaria del servidor.

```sh
systemctl cat arcana-server-update.timer arcana-server-update.service
journalctl -u arcana-server-update.service --since "2026-12-21 00:00:00" --until "2026-12-21 23:59:59" --no-pager
```
