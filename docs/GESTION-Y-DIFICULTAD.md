# Gestión y dificultad de Supervivencia

La dificultad se elige al crear una sala de Supervivencia.

| Nivel | Vida enemiga | Daño enemigo |
|---|---|---|
| Fácil | ×0,5625 | ×0,75 |
| Normal | ×0,75 | ×1 |
| Difícil | ×1,5 | ×1,5 |
| Infernal | ×2 | ×2 |

Se aplica a todas las especies y se combina con el nivel de amenaza, el grupo
y los modificadores de los especiales. Las estadísticas del defensor y los
premios conservan sus reglas. Las fuentes de daño pendientes conservan la
potencia del atacante, incluso después de morir. Las fisuras, el bombardeo y
la detonación usan esa misma potencia, sin duplicar el multiplicador.

El nivel elegido forma parte de `WorldOptions`, de la sala y del estado de
Supervivencia. Se mantiene al reconectar y al reiniciar la sala.

## Gestión desde Mi perfil

El apartado **Gestión del juego** está disponible para la cuenta conectada con
el rol `isAdmin`, el permiso de administración existente en Firebase. No se
incluyen cuentas ni UID privilegiados en el cliente. El servidor vuelve a leer
el rol dentro de la transacción que guarda cada modificación.

La gestión permite activar o desactivar las salas online, cada modo, cada mapa disponible y los anuncios. `gameConfig/availability`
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

Los menús consultan la configuración al arrancar y cada 30 segundos. Las preferencias de los controles táctiles se guardan en el dispositivo.

Los especiales conservan el cuerpo oscuro y la electricidad bajo congelación,
quemadura y otros estados. El hielo del mago mantiene su indicador con menor
opacidad. El escudo frontal conserva sus reglas: congelar o aturdir lo desactiva.
