# Fase 6D · Diagnóstico de transmisión y comparación CFE

Base `f67420e`. Se conservan los hallazgos originales y los controles de [6C](../phase-6c/README.md).

## ARC-002 · Resuelto para el despacho y el contrato común

Cada perfil registrado aporta país, organismo, espacio de nombres, criterios de identificación y, cuando corresponde, comparación fiscal. La selección y el despacho usan claves estables. Se mantienen los rótulos visibles, las secciones por país, las filas ARCA en `rows` y la separación entre `rows` y `fiscal`.

La API amplía `issues` en lugar de enviar una segunda colección. `countryCode` y `authority` identifican el perfil tanto en el informe como en sus diagnósticos. Pueden faltar ante identificación incierta. `ruleId` agrupa por organismo, clase, campo técnico y código cuando se conocen. Para localizar una ocurrencia se necesitan además archivo, comprobante, ruta e ítem. El código original sigue en `code`.

| Evidencia | kind |
|---|---|
| Ausencia obligatoria o elemento vacío | required_missing, empty |
| Formato o valor incorrecto | invalid_format, invalid_value |
| Incompatibilidad o diferencia aritmética | incompatible_fields, amount_mismatch |
| Revisión local o comprobación pendiente | warning, unverified |
| Mensaje leído en la respuesta | reported |

La gravedad `severity` se conserva separada del tipo de evidencia. Una diferencia aritmética puede ser orientativa. Los controles sin clasificación específica retienen su nivel y mensaje. Un acuse leído del XML no autentica al remitente. Se respetan las recomendaciones ausentes cuando el servicio no respalda el código.

La vista prioriza errores y muestra los datos disponibles, incluidos valor, expectativa y acción. Los clientes anteriores pueden seguir leyendo `level`, `message` y las demás propiedades originales. Se conservan filtros, copia, búsqueda y las 17 columnas del bloque de diagnósticos CSV. La fase 6E podrá aprovechar estas claves para navegación y presentación.

## CMP-003 · Resuelto para campos CFE identificables

La comparación fiscal usa decimal para una lista explícita de importes, tasas, cantidades y precios del [esquema local](../../../backend/Schemas/Uruguay/CFEType.xsd). Conserva los literales y compara como texto si no se pueden interpretar con precisión dentro del rango admitido. No aplica tolerancia ni convierte monedas. La comparación estructural sigue mostrando escala y orden.

Los ítems se agrupan por un único par TpoCod y Cod, o por NroLinDet cuando no hay CodItem. Una renumeración sigue visible. Las referencias individuales se agrupan por emisor, tipo, serie y número. Claves incompletas, globales, repetidas o varios códigos de producto requieren revisión. Se conservan cantidades y valores sin asociar por índice. La coincidencia de una referencia no demuestra el alcance del ajuste.

## Preparación para Translog

`translogLocation` y `databaseField` quedan opcionales. El [relevamiento argentino](../../mapping/argentina/README.md) es parcial. La configuración contable puede determinar una moneda de transmisión distinta de la original. Para un cruce futuro habrá que distinguir importes originales, principales y legales, verificar el maestro del receptor y las equivalencias de IVA, y confirmar las relaciones directas o por aplicaciones según factura, NC o ND. Las etiquetas de interfaz no prueban relaciones ni reglas fiscales. No se conectó ninguna BD ni se añadieron validaciones sobre esas observaciones.

## Verificación

[Pruebas focalizadas](../../../Tests/UnifiedDiagnosticsTests.cs) con ejemplos sintéticos para los cuatro perfiles, HTTP y Swagger, ausencia, vacío, formato, incompatibilidad, importes, claves independientes del idioma, permutaciones, multiplicidad, referencias globales y precisión. La regresión de recomendaciones ARCA detectada durante el desarrollo quedó corregida.

Pasaron 484 pruebas .NET, 15 nuevas, sin fallos ni omisiones. Pasaron restore, build, verificación de formato y auditoría NuGet con transitivas. VSTest usó su directorio temporal alternativo. En frontend pasaron npm ci con caché local, build, Prettier y npm audit. Ninguna de las auditorías de dependencias notificó vulnerabilidades.

Pasaron git diff --check y npm run smoke con Chromium aislado, servicios locales, temas claro y oscuro y pantalla móvil. Se comprobó el orden de los errores y la exportación CSV de los cuatro perfiles.
