# Gestión y dificultad de Supervivencia

La dificultad se elige antes de empezar, en una partida local o al crear una sala.

| Nivel | Vida enemiga | Daño enemigo |
|---|---|---|
| Fácil | ×0,75 | ×0,75 |
| Normal | ×1 | ×1 |
| Difícil | ×1,5 | ×1,5 |
| Infernal | ×2 | ×2 |

Se aplica a todas las especies y se combina con el nivel de amenaza, el grupo
y los modificadores de los especiales. Las estadísticas del defensor y los
premios conservan sus reglas. Las fuentes de daño pendientes conservan la
potencia del atacante, incluso después de morir. Las fisuras, el bombardeo y
la detonación usan esa misma potencia, sin duplicar el multiplicador.

El nivel elegido forma parte de `WorldOptions`, de la sala y del estado de
Supervivencia. El guardado local pasa a versión 4. Los guardados anteriores se
abren en Normal; los nuevos conservan el nivel al continuar y al reiniciar.

## Gestión desde Mi perfil

El apartado **Gestión del juego** está disponible para la cuenta conectada con
el rol `isAdmin`, el permiso de administración existente en Firebase. No se
incluyen cuentas ni UID privilegiados en el cliente. El servidor vuelve a leer
el rol dentro de la transacción que guarda cada modificación.

La gestión permite activar o desactivar partidas multijugador, partidas locales,
el laboratorio, cada modo, cada mapa y los anuncios. `gameConfig/availability`
conserva la disponibilidad y `gameConfig/advertising` sigue siendo la fuente
de publicidad. Las escrituras de ambos documentos son atómicas; la revisión
de ambos evita sobrescribir cambios de otro administrador o del control de
anuncios anterior. Las compras y los roles no se modifican.

`GET /game/availability` expone solo las opciones públicas. La escritura en
`POST /account/management` necesita una sesión verificada y el rol administrador.
El SDK Admin escribe mediante IAM, por lo que no se amplían las reglas de
escritura de Firestore para clientes. Las revisiones y los valores recibidos se
validan antes de aplicarlos.

Las opciones desactivadas se retiran de los selectores y de la lista de salas.
El servidor relee la configuración antes de crear una sala o aceptar una nueva
entrada, la comprueba otra vez antes de publicar el mapa generado y la renueva
periódicamente para detener nuevos reinicios. Las partidas ya iniciadas y sus
reconexiones continúan. Un modo desactivado no concede nuevas partidas por
reiniciar Supervivencia o terminar la serie.

Los menús consultan la configuración al arrancar y cada 30 segundos; la creación
local vuelve a consultarla. Sin conexión, el modo local utiliza la última
configuración guardada en el dispositivo. Una modificación remota no puede
llegar a un dispositivo mientras permanece desconectado.

Los especiales conservan el cuerpo oscuro y la electricidad bajo congelación,
quemadura y otros estados. El hielo del mago mantiene su indicador con menor
opacidad. El escudo frontal conserva sus reglas: congelar o aturdir lo desactiva.
