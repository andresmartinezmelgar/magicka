# Recuperar Arcana Arena después de reinstalar la Raspberry

El despliegue de ServidorProyectos utiliza estas direcciones:

| Uso | Dirección |
| --- | --- |
| Web y API del juego | https://familiamelgar.duckdns.org |
| Partidas | wss://familiamelgar.duckdns.org/play |
| Archivos familiares | https://familiamelgar.duckdns.org:8443/web/client |

El juego escucha internamente en 27015 y Nginx publica HTTPS/WSS por 443. El puerto 8443 corresponde al archivo familiar.

El cliente y el dashboard local consultan `arcana-arena-f2997`, documento `publicConfig/pvpServer`. Su campo `url` debe contener la dirección WSS de la tabla. El dominio también debe figurar en Firebase Authentication → Configuración → Dominios autorizados. No hace falta modificar esos valores cuando se mantiene el dominio después de cambiar la SD.

## Configuración privada del servidor

En la Raspberry se necesitan ambos archivos:

- `/etc/servidorproyectos/firebase-config.json`: configuración web correspondiente a `firebase/server.example.json`.
- `/etc/servidorproyectos/firebase.json`: cuenta de servicio del mismo proyecto.

ServidorProyectos monta ambos archivos en modo de lectura y concede acceso al contenedor mediante el grupo `familia-juego`. Fija `ARCANA_PUBLIC_URL` al dominio HTTPS configurado en la máquina y desactiva el túnel automático de Windows. Una URL antigua de Cloudflare dentro del JSON no debe convertirse en la URL de la Raspberry.

El Compose general también transmite `FIREBASE_PROJECT_ID`, `FIREBASE_API_KEY`, `FIREBASE_AUTH_DOMAIN` y `ARCANA_PUBLIC_URL` cuando se definen en el entorno. Los archivos privados requieren sus montajes explícitos; el cliente y la web nunca reciben la cuenta de servicio.

## Reparar la instancia activa sin compilar

Desde el repositorio actualizado de ServidorProyectos, con los dos JSON ya restaurados:

```bash
cd "$HOME/ServidorProyectos"
git pull --ff-only origin main
sudo python3 instalar.py reparar-juego
```

La reparación verifica la imagen local, bloquea el actualizador, comprueba que no hay conexiones, reservas ni escrituras pendientes y cierra temporalmente la admisión. Reinicia únicamente `server` mediante `--no-build --pull never --no-deps`. Conserva los volúmenes y comprueba las recompensas y las dos API del dashboard. Si falla, restaura la configuración anterior y vuelve a arrancar esa misma imagen. Rechaza cambios que eliminarían personalizaciones del Compose.

Si existe `rolling.json` del actualizador Nginx/Compose, identifica la generación activa, su imagen y su puerto real, aunque la instancia original ya no reciba partidas. Conserva los volúmenes, los ajustes y los límites de recursos. Durante la validación bloquea temporalmente únicamente el destino de esa generación en Nginx y mantiene las rutas de versiones anteriores. Actualiza el identificador del contenedor en el estado del actualizador, incluso después de una restauración, y guarda una copia privada de recuperación. Un override persistente transmite también Firebase a las próximas generaciones. El supervisor por generaciones conserva los grupos adicionales necesarios para leer las credenciales protegidas.

La reparación se detiene si la generación activa tiene conexiones, reservas, escrituras o un cambio de versión pendiente. Si aparece actividad inesperada en un reemplazo, conserva ese proceso. No borra `rolling.json` ni detiene las generaciones anteriores para forzar la operación.

## Comprobación

```bash
curl --fail https://familiamelgar.duckdns.org/health
curl --fail https://familiamelgar.duckdns.org/info
curl --fail https://familiamelgar.duckdns.org/api/dashboard/history
curl --fail https://familiamelgar.duckdns.org/api/dashboard/live
```

`/health` confirma el proceso. `/info` debe indicar `rewardsAvailable: true`. Ambas API del dashboard deben devolver 200 y `schemaVersion: 1`, incluso sin partidas. Una página que abre con API 503 todavía no dispone de estadísticas: hay que recuperar Firebase Admin en el servidor. No se resuelve haciendo públicas las colecciones privadas ni cambiando la dirección del cliente.

Los cambios de código del juego y del dashboard se distribuyen con la próxima publicación solicitada. La reparación de configuración utiliza la imagen ya instalada y no requiere publicar una APK.
