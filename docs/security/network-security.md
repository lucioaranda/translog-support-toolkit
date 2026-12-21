# Frontera de red

Kestrel acepta URLs HTTP(S) explícitas en localhost, 127.0.0.1 o [::1]. Rechaza modo compartido, comodines, endpoints alternativos de Kestrel, HTTP_PORTS, HTTPS_PORTS y activación automática de cabeceras reenviadas. No recarga endpoints. Vite dev y preview exigen host local y CORS desactivado.

La API comprueba la IP remota cuando está disponible. Ambos servidores validan Host y Origin HTTP(S) local si se envía, y rechazan Sec-Fetch-Site cross-site. Sin Origin se admiten clientes locales. No se habilita CORS en la API. Swagger y el JSON de OpenAPI pasan por la misma protección en ambos entornos. 403 indica rechazo del filtro. Un mensaje HTTP malformado puede rechazarse antes.

Estos controles reducen solicitudes de otros sitios y ataques por resolución DNS cambiante. No identifican usuarios. Otros puertos locales se consideran de confianza y un intermediario local puede ocultar el origen remoto. No publicar dist ni reenviar puertos.

Un servicio compartido requeriría diseño separado con autenticación, autorización por operación, TLS, orígenes explícitos, protección CSRF según la sesión, proxies confiables delimitados, Swagger restringido o desactivado, cuotas por identidad, tiempos máximos, revisión de registros de infraestructura y pruebas desde otra máquina. No existe una opción habilitada para ese despliegue.
