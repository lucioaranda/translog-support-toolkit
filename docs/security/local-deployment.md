# Ejecución local segura

Usar .NET 10 LTS y Node 22.12+ en una sesión privada. Desde la raíz, en dos terminales separadas, seguir el [README](../../README.md#ejecución-local). Arrancar la API con `dotnet run --project backend --urls http://localhost:5050` y Vite con `cd frontend && npm run dev`. Abrir http://localhost:5173. Usar ejemplos sintéticos para Swagger en http://localhost:5050/swagger.

El valor por defecto sin perfil es http://localhost:5050. El perfil Api de launchSettings.json declara HTTPS 60507 y HTTP 60508 en localhost. Pasar --urls como arriba para coincidir con el proxy. HTTPS requiere certificado local. En un IDE comprobar los puertos efectivos. Si Vite cambia el puerto, usar la dirección local que anunció.

Mantener `Security__Mode=Local` y `VITE_SECURITY_MODE=Local` o dejarlos sin definir. Quitar DEBUG para servir con Vite. No habilitar reenvíos del IDE, contenedor, túnel ni escritorio remoto compartido. El HTTP local va en claro. En Linux verificar con `ss -lnt` que los puertos solo aparezcan en 127.0.0.1 o [::1]. Detener con Ctrl+C ante cualquier otra escucha. Revisar [red](network-security.md) antes de cambiar la configuración.

## Reversión

Detener ambos servicios. Antes de integrar, volver a main con el árbol limpio. Después de integrar, crear una rama desde main y revertir el commit de integración con `git revert -m 1 <merge>` si main es el primer padre, o `git revert <squash>` si se compactó. Para commits separados revertir primero documentación y luego 7448c61. Recompilar y probar ambos componentes juntos. Revisar el cambio vía PR. La versión previa vuelve a exponer búsquedas en registros y pierde controles de red. Mantenerla aislada y usar solo ejemplos.
