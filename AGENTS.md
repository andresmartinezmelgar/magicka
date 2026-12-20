# Trabajo en este repositorio

- No compilar, exportar instaladores, ejecutar flujos de compilación ni crear tags o releases por cada cambio. El usuario indicará expresamente cuándo hacerlo.
- Los cambios de código pueden subirse a la rama de pruebas sin iniciar compilaciones ni publicaciones. Revisar los disparadores de GitHub Actions antes de subirlos.
- Si una comprobación necesita compilar, dejarla pendiente hasta la indicación del usuario y comunicarlo con claridad.

## Publicación estable
- «APK y tag», «APK y versión» o una solicitud expresa de publicación estable significa **todas** las plataformas: Android ARM64, AAB, Windows ZIP/RAR, fuentes del servidor y Observatorio, una sola VERSION y un solo tag estable de main.
- Lanzar el flujo de publicación completo con las credenciales permanentes de GitHub, sin pasos de firma ni instalación administrativa adicionales por cada actualización. Solo publicar cuando todas las comprobaciones pasen. No publicar APK aislada, ni sustituir tags o releases estables.
- Comprobar la descarga y SHA-256, y verificar /health, /version.json y los recursos web públicos de Raspberry. No dar por publicado el despliegue si falla la comprobación real.
- Mantener los límites de montajes, privilegios y acceso a los archivos personales; nunca modificar datos o volúmenes del servidor de archivos.
