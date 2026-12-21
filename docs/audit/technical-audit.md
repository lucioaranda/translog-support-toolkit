# Arquitectura y mantenimiento

## Recorrido de una solicitud

La solución contiene Api (ASP.NET Core, net8.0, nullable) y Tests (xUnit, sin nullable explícito, referencia a Api). El tercer componente es la SPA React 19, TypeScript estricto, ES2022, Vite 7 y Tailwind 4. No hay referencia inversa de Api a Tests ni ciclo de proyectos observado. Los tests leen ejemplos de la SPA por ruta relativa. El frontend consume JSON del mismo origen mediante el proxy de Vite. Sus interfaces se mantienen a mano, sin validación de esquema en ejecución.

Program registra cuatro catálogos, cuatro ICountryAnalyzer y Analysis como singleton. Los catálogos se leen de disco al construirlos. La mutación por análisis queda en Report y en validadores instanciados por documento. Los diccionarios públicos readonly protegen la referencia, no su contenido. Conservarlos inmutables antes de permitir recargas concurrentes.

Los cuatro controladores de catálogo exponen GET. XmlController traduce InvalidDataException en 400, Analysis.Read escoge el primer Matches y cada Inspect llena el DTO. SafeXml combina admisión, desempaquetado, anotaciones fiscales y depuración. El orden AR, PY, CL, UY es observable (ARC-001). El return temprano de Analysis evita el recorrido general de vacíos cuando ya hay un informe nacional. Así, la descripción general del README sobre hojas vacías no equivale a un control universal.

Profile solo es base de Paraguay, que redefine Inspect sin delegar en base. La proyección Labels.Zip de Profile.Inspect carece de consumidor actual en los cuatro perfiles. Eliminarla solo después de fijar el contrato de fragmentos. DgiValidator.Analyze concentra en más de 120 líneas identificación, fechas, detalle, CAE, totales y referencias. SiiValidator.Amounts mezcla ajustes, retenciones, conversión indirecta y pagos. Los partial de SifenValidator comparten section, category e item, de modo que un cambio de orden afecta la ruta informada. Extraer primero funciones puras con operandos y alcance explícitos.

## Reutilización basada en diferencias observadas

Las rutas son relativas a backend salvo donde se indica. Los nombres de clase coinciden con los archivos, con excepciones indicadas.

|Implementación y método|Diferencia y coste actual|Unidad reutilizable y beneficio|Riesgo al extraer|
|---|---|---|---|
|Services/Argentina/ArcaDocument (ArcaXml.Child), Paraguay/SifenXml.Values, Chile/SiiXml.Map, Uruguay/DgiXml.Read|Primero por nombre, primera hoja agrupada, concatenación o namespace estricto con límite 512. Se pierde procedencia al aplanar.|Selector de hijos con resultado ausente, vacío, múltiple o válido y ruta expandida. Evita atribuir hojas vecinas.|Alto en SOAP y ejemplos sin namespace. Mantener selección por adaptador.|
|Esos cuatro PathOf|Solo PY y CL indexan determinados repetidos. AR añade índices en el llamador. UY separa ítem.|Ruta con URI e índice por hermano para comparación y diagnóstico.|Medio. Conservar alias legible y ruta antigua.|
|ArcaXml.Date, SifenValidator.Time, SiiXml.Date, DgiValidator.Date local|AAAAMMDD, fecha con hora o fecha ISO. La política histórica cambia por país.|Resultado tipado con motivo de fallo. Reutilizar calendario ISO y preservar zona fiscal.|Medio si se interpreta fecha local como UTC.|
|ArcaArithmeticValidator.Read, SifenAmounts.Num, SiiXml.Num, DgiXml.Num|Signo, cotas y fracción distintos. Un null puede significar ausente o inválido.|Conversión invariante con política local y trazabilidad del valor original.|Alto si se homogeneizan escalas, porcentajes o redondeos.|
|AssociatedDocumentsValidator.ValidCuit, SifenValidator.Dv, SiiXml.ValidRut, DgiValidator.Digit|Distintos pesos, letras y casos de resto. Reutilizar un módulo 11 genérico ocultaría excepciones.|Compartir formato del resultado y vectores de control. Conservar algoritmos separados.|Alto en ceros iniciales y documentos especiales.|
|Services/*/*Catalog.Search y Controllers/*Controller.Search|AR/PY buscan prefijo sin acento, CL/UY subcadena y prioridad exacta. Cuatro límites 120.|Normalizador de consulta y contrato de filtros, índice por contexto versionado. Evita repetir búsquedas.|Medio en ceros iniciales, eventos y códigos alfanuméricos.|
|ArcaResponseValidator.Check, SifenResponses.Read, SiiResponses, Uruguay.Inspect|Servicio, lote, intercambio y acuerdos de partes tienen semánticas diferentes.|Sobre común de mensaje, glosa y remitente, con intérpretes locales. Evita convertir estado en error.|Alto si se colapsan etapas de autorización.|
|SifenEnvelope.Schema, SiiSecurity.Schema, DgiSecurity.Build e Inspect|Resolución local y límites 30, 50 y 8. Distinta selección de raíz y versión.|Cargador local y recolector acotado con indicador de truncado.|Alto si se mezclan SiiTypes o catálogos de distintas versiones.|
|SifenEnvelope.Signature, SiiSecurity.Verify, DgiSecurity.Verify|Repiten segunda lectura, certificado y resultado. Cambian destino, transformaciones y momento de vigencia.|Evidencia común de integridad y confianza. Mantener perfiles explícitos por organismo.|Alto en selección del nodo y preservación del original.|
|ArcaDocument.Add, SifenValidator.Fail, SiiValidator.Flag, DgiValidator.Flag|La misma incidencia lleva origen, número y severidad de formas diferentes.|Constructor común del diagnóstico propuesto, con certeza separada.|Medio al modificar filtros y CSV.|
|Comparators/*Comparator, frontend/src/components/*Details y Results|Claves, emparejamiento, tablas y filas de exportación repetidos con distintas cardinalidades.|Separar candidatos, decisión y presentación. Una sola proyección para copia y CSV. SafeXml y api.csv ya centralizan controles.|Alto si se pierde una revisión manual o un valor oculto.|

## Comparación

Comparator.Flatten distingue URI mediante alias compartidos y atributos mediante @. Ignora prefijo, comentarios, espacios exteriores y orden entre hermanos de nombres distintos. Indexa los de igual nombre y concatena texto directo mixto. Un cambio de posición de texto entre hijos puede desaparecer. Un contenedor con hijos sin texto ni atributos no tiene fila propia. Dos vacíos se rotulan Vacío. Dos valores ocultos idénticos solo acreditan la misma máscara. No hay normalización universal de fechas o importes. Conservar estos límites en la interfaz.

- AR alinea detalles por número y repetición. AttachRequestValues exige unicidad y excluye conflictos conocidos de tipo, punto, CUIT y extremo, pero permite claves faltantes. Same intenta decimal incluso para algunos identificadores. Las filas fiscales se agregan a rows. Véase CMP-002.
- PY usa CDC válido y único para respuestas y referencia electrónica para notas. Por dCodInt repetido pide revisión. Con un único par de la misma clase de nota o no nota permite cotejo exploratorio aunque difieran los CDC. La rama histórica sin v150 busca la nota en el segundo argumento. No generalizar simetría.
- CL combina RUT normalizado, tipo y folio sin ceros iniciales. Exige unicidad bilateral y una referencia individual para Linked. Agrupa productos, referencias e impuestos y contrasta huellas del contenido original serializado. CMP-001 muestra por qué deben mantenerse correlacionados los campos.
- UY indexa emisor, tipo, serie y número literales. Permite un acuse y una nota de referencia única, excluye globales y deja sin asociación automática duplicados. Conserva cambios de escala y cruces por posición (CMP-003). Un importe menor no acredita invalidez de una nota parcial en ningún país.

Un motor común puede emitir candidato, motivo, cardinalidad y decisión por dirección. Cada adaptador debe validar la clave, decidir qué diferencias son esperables y preservar incertidumbre. Probar las cuatro direcciones factura/nota antes de cambiar rows o fiscal.

## Coste relativo y dependencias

Cambiar una descripción o alta de código en JSON existente es XS–S más revisión de fuente, guía, contexto, test y reinicio. Nuevo tipo o tasa histórica es M por matrices, excepciones y fechas. Una fórmula es M–L por los casos de borde. Otro XSD es L por imports, versiones, despliegue y fixtures firmados. Añadir una teoría cercana es S. Un país nuevo es XL por DI, DTO, comparador, esquemas, catálogo, panel y pruebas. Un módulo independiente es L–XL según persistencia y autorización. No hay evidencia que justifique migrar la tecnología. Versionar datos declarativos y mantener decisiones condicionales complejas en código comprobable.

Api referencia Swashbuckle.AspNetCore 6.6.2. Tests usa Mvc.Testing 8.0.19, Test.Sdk 17.11.1, xunit 2.9.2 y runner 2.8.2. project.assets.json resolvió 6 y 53 bibliotecas respectivamente, con solapamiento y referencia de proyecto. Sin packages.lock.json versionado. Frontend declara 13 dependencias y package-lock registra 121 rutas además de la raíz, incluidas variantes opcionales. npm ci instaló 44 en Linux. Ver DEP-001 y [verificaciones](verification-results.md).
