# Firma de versiones e aislamiento de archivos

El juego mantiene sus datos y registros en sus dos volúmenes Docker propios.
El actualizador rechaza montajes del host, volúmenes externos, volúmenes con
opciones de bind, montajes del socket Docker y configuraciones privilegiadas.
Solo se admiten las dos credenciales Firebase explícitas en modo de solo lectura.
No se cambia Docker globalmente, ni se borra un volumen, ni se modifica el servidor
de archivos. La revisión de montajes no convierte Docker en una VM ni protege
contra una vulnerabilidad del kernel, un administrador comprometido o el acceso de red.

## Publicación automática

La petición expresa de APK y tag lanza una única publicación estable desde main:
el flujo `publish-requested.yml` activa CI, exige todas las pruebas y genera APK
ARM64, AAB, Windows ZIP/RAR y el tag del mismo código del servidor y Observatorio.
La release permanece en borrador hasta que todos los paquetes estén presentes
y verificados. Nunca se reescribe una release estable ni se mueve su tag.

GitHub Actions utiliza los cuatro secretos permanentes de firma Android que ya
existen. La clave RSA se utiliza también para la firma SSH de Git (formato
separado de la APK), solo en el runner y mediante archivos temporales privados
eliminados al terminar. No se publica la clave privada ni se pide una clave nueva
al dueño. Se comprueba que la clave corresponda al certificado permanente
SHA-256 f49dac1893129388c9292f3257a90ab3d890d9d931dbbff2c7e6d6d6b913bd0c.

El código del actualizador contiene la clave pública fijada de ese certificado;
no acepta claves incluidas en la versión descargada. Si el administrador instaló
explícitamente otro pin local, se respeta: su sustitución requiere una migración
de confianza autorizada. El servidor comprueba la firma Git, el tag, el commit y
VERSION antes de construir fuentes limpias. La confianza de esta modalidad
depende de GitHub Actions y de sus secretos: no equivale a una clave offline
independiente. Un tag firmado no elimina riesgos de dependencias externas mutables.

La publicación ejecuta una comprobación pública del servidor, version.json y
recursos del Observatorio; no presume que la Raspberry ya esté actualizada.
La actualización del supervisor instalado no es lo mismo que actualizar la imagen
Docker. Se mantiene la instalación vigente y nunca se intervienen los servicios
de archivos. El instalador de seguridad permite auditar montajes y actualizar
el supervisor sin tocar partidas, exclusivamente durante mantenimiento autorizado.
