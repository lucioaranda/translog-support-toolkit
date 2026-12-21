# Decisión para soporte

Mantener el uso privado como herramienta de diagnóstico y abrir 6A y 6B en paralelo. Antes de aconsejar un cambio en Translog, comprobar organismo, versión y comprobante. **En particular, no indicar una corrección del CAE basándose solo en E04.** La [tabla 4.3 oficial](https://www.efactura.dgi.gub.uy/files/formato_mensajes_respuesta_v19-pdf?es) contradice la anotación del esquema local.

El producto compila y el flujo de navegador funciona. Los cuatro perfiles operan sin conexión fiscal. Son fortalezas los límites de entrada, las referencias de catálogo, los estados separados del lote, los casos sintéticos y la verificación local de firmas antes de presentar el XML depurado.

|Gravedad|Crítica|Alta|Media|Baja|Informativa|
|---|---:|---:|---:|---:|---:|
|Casos|0|5|13|3|2|

De 23 registros, 11 se reprodujeron, 9 se confirmaron al inspeccionar código y 3 son límites conocidos. No se registraron casos solo probables o hipotéticos. La certeza se refiere al comportamiento descrito. La exposición pública o un perjuicio fiscal efectivo no se presuponen.

## Cinco riesgos altos

|Caso|Decisión que podría inducir|Medida inmediata de soporte|
|---|---|---|
|FIS-UY-001|Revisar CAE ante un problema de firma|Conservar glosa, versión y remitente. Contrastar el mensaje v19.|
|CMP-001|Descartar cambios entre productos repetidos de un DTE|Leer líneas completas en la comparación XML.|
|FIS-UY-002|Dar por conciliado un neto solo porque coincide el IVA|Sumar por indicador y aplicar ajustes y modalidad de precios.|
|FIS-AR-001|Pasar por alto una cotización PES ausente o cero|Revisar MonCotiz contra 10039.|
|ARC-001|Analizar un CFE como ARCA|Confirmar perfil, raíz y cantidad de documentos antes de interpretar resultados.|

## Límites de la decisión

363 casos aprobados, 104 muestras procesadas y 28 hashes locales coincidentes con los manifiestos ofrecen una base de regresión. No se verificaron todos los códigos contra cada edición histórica, la identidad binaria de los paquetes remotos, el estado fiscal de operaciones ni muestras reales. No hubo prueba de carga concurrente ni certificación de accesibilidad, confianza de certificados o seguridad en red. Las consultas de paquetes no indicaron vulnerabilidades conocidas. Revisar [seguridad](security-audit.md) antes de ampliar acceso y [prioridades](implementation-roadmap.md) antes de ampliar módulos.
