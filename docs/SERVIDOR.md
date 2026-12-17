# Servidor y conexiones

El cliente utiliza el directorio online para localizar el servidor dedicado. El servidor se ejecuta como proceso independiente o en Docker.

## Salas

`GET /rooms` devuelve servidor y salas sin revelar contraseñas. `POST /rooms` permite crear una sala; requiere `serverPassword` si está configurada. El saludo WebSocket selecciona `roomId` y `roomPassword`, además de la contraseña del servidor.

Hay hasta 16 salas, cada una con 2–16 plazas, incluidas las de bots. Duelo utiliza exactamente dos plazas y Defensa admite 1–4 defensores. Las salas creadas se eliminan tras 2 minutos sin personas conectadas; los bots no impiden esa limpieza. Su simulación se pausa mientras no haya personas conectadas. La sala principal permanece. El aforo, la simulación, los jugadores, los marcadores y los mensajes son independientes por sala. Las salas no persisten al reiniciar; las cuentas y recompensas requieren la configuración Firebase del servidor.

## Parámetros

| Variable | Predeterminado | Valores |
|---|---|---|
| `SERVER_NAME` | Arcana Arena | Nombre del servidor |
| `GAME_MODE` | warfare | `duel`, `arena`, `warfare`, `defense` |
| `ARENA_MAP` | Classic; Bastion en Defensa | Identificador del mapa compatible con el modo |
| `GAME_PORT` | 27015 | Puerto TCP entre 1024 y 65535 |
| `DISCOVERY_PORT` | 27016 | Puerto UDP entre 1024 y 65535 |
| `MAX_PLAYERS` | 8; 4 en Defensa | 2–16; en duelo siempre 2; Defensa 1–4. Vacío utiliza el valor del modo |
| `BOTS` | 0 | Ocupan plazas; se reserva al menos una plaza para una persona |
| `FRIENDLY_FIRE` | true; false en Defensa | `false` desactiva el daño a aliados; Defensa lo mantiene desactivado |
| `SCORE_LIMIT` | 15 | Bajas necesarias en duelo/arena |
| `TICKETS` | 75 | Tickets iniciales por equipo en guerra |
| `SERVER_PASSWORD` | vacía | Contraseña opcional del saludo; máximo 128 caracteres |
| `ARCANA_LOG_LEVEL` | Information | `Trace`, `Debug`, `Information`, `Warning`, `Error`, `Critical` |
| `ARCANA_LOG_DIRECTORY` | Datos locales de usuario / ArcanaArena / logs | Carpeta del servidor dedicado; Docker usa `/app/logs` |

Estos ajustes configuran la **sala principal** del servidor dedicado. Las salas adicionales tienen sus propias opciones, elegidas desde el launcher. La contraseña del servidor autoriza tanto entrar como crear salas.

Los ajustes se leen al iniciar el proceso. Después de editar `.env`, recrear el contenedor:

```sh
docker compose up -d --build --force-recreate
```

## Conexión segura

El directorio publica la dirección WSS del servicio, por ejemplo `wss://juego.example.com/play`. El contenedor atiende HTTP y WebSocket. El proxy termina TLS y reenvía las conexiones. El cliente verifica la instancia anunciada antes de enviar credenciales de cuenta.

## Internet

En un VPS, abrir TCP `GAME_PORT` en el cortafuegos del servidor. En una conexión doméstica con IP pública, reenviar ese puerto TCP del router al equipo que ejecuta el servidor. Una IP privada o una red con CG-NAT necesita un acceso de red que haga alcanzable al servidor; introducir la IP privada desde otra red no basta.

El puerto UDP de descubrimiento no es necesario para jugar por IP desde Internet. No se realiza apertura automática de puertos ni se instala un servicio en el router.

## Modos

- **Defensa / Supervivencia**: `GAME_MODE=defense` selecciona Anillos (`Bastion`) por defecto. De uno a cuatro defensores, enemigos continuos y dos vidas por jugador.

- **Duelo**: dos plazas; gana el equipo que llega a `SCORE_LIMIT`.
- **Arena**: todos contra todos; gana el jugador que llega a `SCORE_LIMIT` bajas.
- **Guerra**: dos equipos. Capturar un punto requiere permanecer cerca; una presencia rival disputa la captura. La ventaja de puntos desgasta tickets rivales. Morir consume un ticket del propio equipo. Gana quien deja al rival sin tickets.

El servidor reinicia la partida nueve segundos después de terminar. Conserva a los jugadores conectados y restablece vida, puntos, estadísticas y energía.

## Diagnóstico

El servidor escribe JSONL con versión, sesión, conexiones, salas, tick y trazas de excepciones. Registra métricas de simulación cada 30 segundos. Compose conserva los archivos en el volumen `server-logs`. [Interpretación y extracción de logs](DIAGNOSTICO.md).


```sh
curl http://127.0.0.1:27015/health
curl http://127.0.0.1:27015/info
curl http://127.0.0.1:27015/rooms
docker compose logs --tail 100 server
```

Si `/health` funciona localmente pero otro PC no conecta, comprobar que el puerto TCP es accesible desde ese otro equipo. Si se puede conectar por IP pero no aparece en LAN, comprobar específicamente UDP, el puerto de búsqueda y el encaminamiento de broadcast.

Para detener: `docker compose down`. Las estadísticas de esta versión son de la partida actual y se reinician al apagar el proceso.

## Compatibilidad: protocolo 8

La versión v0.10.0 añade objetos aleatorios al Coliseo. El servidor decide sus posiciones iniciales y sus recolocaciones; los clientes solo las representan. Los snapshots transmiten objetos y espera de reaparición, mejoras acumuladas y elementos del lanzamiento activo; la recogida y sus efectos se calculan en el servidor. La sala y el saludo replican el mapa elegido. Actualizar cliente y servidor juntos; los clientes anteriores son rechazados. Para el servidor dedicado: `docker compose up -d --build`.

El mapa se elige en **Crear sala → Mapa**. Para la sala principal del servidor dedicado, `ARENA_MAP=Classic` mantiene la arena original y `ARENA_MAP=Citadel` selecciona la Ciudadela. En guerra, esta última exige 15 segundos seguidos de control total y no utiliza tickets para la victoria.

## Docker desde 0.21.0

[Instalación del actualizador por tags estables para Raspberry Pi](RASPBERRY-ACTUALIZACION.md).
Comprueba nuevas Releases cada 30 minutos, aplaza la sustitución si detecta
jugadores y comprueba la versión arrancada con recuperación de la imagen anterior.

La compilación incorpora `scripts/Apply-WindowsUpdate.ps1`, requerido por Arcana.Core. Las variantes Compose guardan logs en `server-logs` y el diario de premios en `server-data`, montado en `/app/data`; el proceso usa `/app/data/rewards` con un usuario sin privilegios. Recrear el contenedor conserva ese volumen. `docker compose down -v` elimina los datos persistentes.

La CI compila y arranca imágenes Linux x64 y ARM64, comprueba HTTP y verifica que el usuario puede conservar datos al recrear el contenedor. ARM64 se comprueba con emulación; el rendimiento de una Raspberry Pi requiere medirlo en la placa. Las credenciales y HTTPS/WSS siguen configurándose para el alojamiento elegido. No se despliega automáticamente ningún servidor.
