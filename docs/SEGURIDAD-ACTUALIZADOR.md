# Firma de versiones e aislamiento de archivos

El juego mantiene sus datos y registros en sus dos volúmenes Docker propios.
El actualizador rechaza montajes del host, volúmenes externos, volúmenes con
opciones de bind, montajes del socket Docker y configuraciones privilegiadas.
Solo se admiten las dos credenciales Firebase explícitas en modo de solo lectura.
No se cambia Docker globalmente, ni se borra un volumen, ni se modifica el servidor
de archivos. La revisión de montajes no convierte Docker en una VM ni protege
contra una vulnerabilidad del kernel, un administrador comprometido o el acceso de red.

## Preparar la firma

En un ordenador administrativo de confianza (no GitHub ni la Raspberry):

    ssh-keygen -t ed25519 -f ~/.ssh/arcana-release

Usar contraseña para la clave privada y conservarla fuera de GitHub. Transferir
solamente el archivo `.pub` a la Raspberry por un canal administrativo de confianza.
Comparar su huella `ssh-keygen -lf arcana-release.pub` en los dos equipos.
La clave de despliegue de solo lectura del repositorio no es una clave de firma.

## Activar en la Raspberry existente (upstream.conf)

Desde un checkout de esta revisión verificado por el administrador:

    sudo python3 scripts/install-updater-security.py --audit-only
    sudo python3 scripts/install-updater-security.py --public-key /ruta/arcana-release.pub

El instalador inspecciona las generaciones desplegadas, bloquea el supervisor durante
la sustitución de sus scripts, conserva configuración y copia privada de los scripts.
No reinicia partidas ni cambia la versión activa. Si encuentra otros montajes,
otra clave o una actualización en curso, se detiene. El instalador es para el modo
progresivo con Nginx; el modo supervisor schema 2 requiere mantenimiento separado.
No se descargará ninguna versión nueva si la firma es ausente o inválida.
Las versiones antiguas ya publicadas no se retocan ni se vuelven a etiquetar.

## Publicar una futura versión

Después de revisar el commit definitivo y antes de publicar su Release, crear
y subir únicamente su etiqueta firmada en el ordenador autorizado:

    git -c gpg.format=ssh -c user.signingkey="$HOME/.ssh/arcana-release" tag -s vX.Y.Z -m "Arcana Arena vX.Y.Z"
    git push origin refs/tags/vX.Y.Z

Sustituir X.Y.Z por VERSION. La etiqueta debe apuntar al commit exacto de la
compilación. Establecer la variable de repositorio GitHub Actions
`ARCANA_RELEASE_SIGNERS` con la línea `propietario ssh-ed25519 <clave pública>`
que también se ha fijado localmente. La CI manual valida la firma antes de
publicar; nunca colocar la clave privada en el repositorio o en Actions.
La Raspberry usa la copia local protegida, no la variable de GitHub ni una clave
descargada junto con el código. Los dos actualizadores verifican la firma SSH,
el nombre exacto de la etiqueta, el commit y VERSION antes de compilar un checkout
nuevo y limpio. Una firma válida autentica las fuentes, no garantiza que las
dependencias externas o imágenes base mutables sean seguras: fijarlas por digest
y verificar su procedencia es una mejora adicional.

Para v0.29.83, la subida del tag firmado activa automáticamente el flujo
`publish-requested.yml`: comprueba firma y commit en main, solicita CI estable
y comprueba la release y sus artefactos. No se sustituye una release existente.
