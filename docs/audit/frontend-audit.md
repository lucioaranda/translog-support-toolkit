# Experiencia de soporte

## Flujo comprobado

Inicio presenta casos ejecutables y tres destinos activos. main.tsx guarda la página en memoria, cierra el menú y restablece el scroll. Los módulos posteriores aparecen deshabilitados. La recarga descarta el trabajo y conserva el tema. Tool admite selección o arrastre, dos entradas ordenadas al comparar y mensajes de carga y error. Ante un reemplazo inválido persiste la selección previa (UI-001). Los 400 text/plain se explican al operador. Otros errores, incluidos tamaño de petición y validación de modelo, comparten un mensaje genérico.

Los cuatro paneles de ArcaCatalog reutilizan SearchPanel con banderas. Esperan 200 ms, cancelan con AbortController, anuncian el estado y muestran de diez en diez. Si la búsqueda cambia, revisar el resultado tras finalizar la espera. La normalización difiere entre países. Un identificador de perfil explícito evitaría combinaciones de banderas. Reference presupone que la fuente contiene un separador y URL HTTPS. Las 1274 entradas obtenidas cumplen ese formato, que conviene expresar en el DTO.

|Pregunta del operador|Respuesta que ofrece hoy|Límite y acción|
|---|---|---|
|¿Qué ocurrió y a quién?|Resumen, gravedad, archivo y datos nacionales. AR distingue lote y detalle. PY muestra CDC. CL muestra documentos y estados. UY distingue acuses.|DGI puede omitir identidad en Firma y XSD. Conservar nivel de sobre separado del comprobante.|
|¿Dónde y por cuánto?|Diagnostics muestra campo, ruta, valor, esperado y recomendaciones cuando existen. SII incorpora línea en Origin.|Faltan operandos tipados y diferencia uniforme. La línea del original no equivale a la línea del XML reformateado.|
|¿Qué significa un código?|Catálogo y enlaces, con glosa remitida y consejo local.|Los filtros son tres para AR, seis para PY y cinco para CL/UY. No hay selector de revisión ni evidencia de pantalla Translog. Destacar FIS-UY-001.|
|¿Está autorizado?|Hay mensajes de organismo y controles locales.|El resumen cuenta incidencias, no autorizaciones. No interpretar ausencia de errores como aprobación.|
|¿Qué cambia?|Tabla de diferencias y XML filtrable por texto y presencia de contenido.|Results usa fiscal ?? rows y excluye Vinculado del contador, pero incluye Esperable e Información. Una lista fiscal vacía puede coexistir con cambios XML. Separar recuentos y mostrar el alcance del filtro.|

La tabla de comparación añade 100 filas, los diagnósticos 50 y la tabla SIFEN 25. El XML se divide por líneas y resalta fragmentos como texto. Copiar incluye mensajes, datos especializados y diferencias incluso fuera del filtro. CSV incluye también filas iguales y secciones con distintas anchuras, útil como informe pero no como tabla uniforme. El botón de copia informa de fallo del portapapeles. Etiquetar alcance y advertir de datos personales antes de compartir. Ver PERF-001 y seguridad.

## Accesibilidad y consistencia

Smoke usó Chromium aislado a 1366×900 y 375×812, activó oscuro y comprobó anchos, filtros, descargas, copia y casos nacionales. Comprobación adicional de DOM confirmó cambio de clase y colores, y Tab alcanzó botón en ambos temas. Controles nativos, label con archivo sr-only, foco por focus-within, role alert y región polite ayudan. En UI-002 se documentan etiquetas insuficientes. Verificar recorrido completo, cierre del menú con teclado, retorno de foco tras navegación y zoom en pruebas futuras.

Por luminancia relativa sRGB de style.css, muted sobre bg da 4,74 a 1 en claro y 9,08 a 1 en oscuro. Sobre paper da 5,04 y 8,13. Son pares de variables, no una certificación de todos los fondos, estados, iconos o combinaciones de clases. No se empleó lector de pantalla. TypeScript strict protege el código compilado, pero res.json no valida el contrato recibido. Mantener ejemplos de respuestas parciales y campos nulos en regresión.
