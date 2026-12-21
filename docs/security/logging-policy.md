# Registros HTTP

En Development y Production la consola de la API conserva eventos de ciclo de vida y un evento estructurado por solicitud que atraviesa LocalSecurity. Campos permitidos por solicitud: método conocido u otro, plantilla estática u otra, estado, milisegundos, identificador aleatorio del servidor, operación y categoría. X-Correlation-ID permite consultar un incidente sin copiar datos en una captura. Un rechazo temprano puede no incluir la cabecera.

Se excluyen los eventos automáticos con URL, parámetros, rutas concretas, cabeceras, ámbitos, nombres de archivo, cuerpos, resultados y mensajes de excepciones. Un fallo inesperado devuelve un mensaje genérico si aún es posible responder. Una desconexión puede registrarse como 499 interno. Vite sustituye errores y advertencias del servidor por mensajes constantes. Menos detalle de diagnóstico implica reproducir fallas con casos sintéticos.

Las búsquedas GET conservan q por compatibilidad. Usar códigos o nombres genéricos. El historial, herramientas de desarrollo, terminal, capturas de red, depuradores y proxies ajenos quedan fuera del filtro. No activar trazas adicionales ni adjuntar registros sin revisión. La aplicación no configura archivo ni retención. Restringir y eliminar capturas locales al finalizar la comprobación.
