# Pruebas y cobertura

## Resultado e interpretación

363 ejecuciones de 101 métodos Fact o Theory sin fallos ni omisiones. El recolector de Microsoft produjo Cobertura con **91,85 % de líneas y 79,05 % de ramas para Api**. Se excluye la tasa del ensamblado Tests. No hay medición de frontend. Cobertura instrumentada del código ejecutable, sin inferencia sobre cumplimiento fiscal, exactitud ni recorrido de todos los parámetros.

|Suite|Métodos|Casos|Objeto y contraste prioritario|
|---|---:|---:|---|
|Argentina|19|61|WSFEv1 CAE y CAEA, FCE, IVA, notas, períodos y aritmética. Falta 10039 y ambigüedad con claves incompletas.|
|Paraguay|33|144|DE, CDC, pagos, eventos, IVA, QR y firma. Probar revisión temporal de 1321, distrito NT 28 y crédito sin entrega.|
|Chile|27|100|DTE, boletas, notas, exportación y estados. Agregar permuta parcial de columnas y perfiles históricos de impuestos.|
|Uruguay|13|47|CFE, CFC, acuses, reporte y SOAP. Priorizar v19, A116–117, C26 por rangos y firma por identidad.|
|Xml|9|11|Admisión, Swagger, privacidad, namespaces, lotes y compatibilidad. Agregar límites exactos de nodos más atributos y selección mixta.|

## Inventario por método

Recuento automático desde UnitTestResult de un único TRX, agrupando argumentos bajo su método. Clasificación aproximada por objetivo predominante de la aserción y vía de acceso. U indica llamada directa y HTTP integración con servidor de prueba. P comprueba resultado positivo, N diagnóstico negativo, L límite o ambigüedad, R regresión o compatibilidad y S control de seguridad. Una teoría puede combinar signos dentro del mismo método. La marca no certifica que tenga las dos polaridades.

|Suite|Método|Casos|Vía|Foco|Componente o regla|
|---|---|---:|---|---|---|
|Argentina|Amount|2|U|P/N|Importes y fiscalidad|
|Argentina|Association|10|U|P/N|Identidad y vigencia|
|Argentina|Compare|3|HTTP|P|Comparación y referencias|
|Argentina|DuplicatedAndBadCuit|1|U|N|Identidad y vigencia|
|Argentina|Fce|3|U|N|Identidad y vigencia|
|Argentina|Fund|1|U|N|Identidad y vigencia|
|Argentina|IncorrectReference|1|HTTP|N|Comparación y referencias|
|Argentina|Isolation|1|U|P R|Perfil, diagnóstico o contrato|
|Argentina|Partial|1|HTTP|P/N|Respuesta o lote|
|Argentina|Period|6|U|P/N|Identidad y vigencia|
|Argentina|Redacted|1|HTTP|P/N S|XML, firma y privacidad|
|Argentina|Regression|3|HTTP|P/N R|Perfil, diagnóstico o contrato|
|Argentina|Required|6|U|P/N|Identidad y vigencia|
|Argentina|ResponseWithoutVat|1|U|P/N R|Respuesta o lote|
|Argentina|Scope|1|U|P/N L|Catálogo y contexto|
|Argentina|Search|5|HTTP|P|Catálogo y contexto|
|Argentina|SentValue|1|HTTP|P R|Comparación y referencias|
|Argentina|UnknownEvent|1|HTTP|N L|Respuesta o lote|
|Argentina|VatRules|13|U|P/N|Identidad y vigencia|
|Chile|Ambiguous|1|HTTP|P/N L|Comparación y referencias|
|Chile|Amounts|16|HTTP|P/N|Importes y fiscalidad|
|Chile|Catalog|7|HTTP|P|Catálogo y contexto|
|Chile|Change|18|HTTP|N|Importes y fiscalidad|
|Chile|Customs|1|HTTP|P/N|Importes y fiscalidad|
|Chile|Diagnostic|11|HTTP|N|Perfil, diagnóstico o contrato|
|Chile|Global|1|HTTP|P/N|Importes y fiscalidad|
|Chile|Gross|1|HTTP|P|Importes y fiscalidad|
|Chile|History|1|HTTP|P/N L|Importes y fiscalidad|
|Chile|Missing|3|HTTP|N|Diagnóstico de campos|
|Chile|Mixed|1|HTTP|P|Importes y fiscalidad|
|Chile|Multiple|1|HTTP|P L|Respuesta o lote|
|Chile|Origins|1|HTTP|P/N|Catálogo y contexto|
|Chile|Pairs|7|HTTP|P|Comparación y referencias|
|Chile|PartialRetention|1|HTTP|P/N|Importes y fiscalidad|
|Chile|Payment|1|HTTP|P/N|Importes y fiscalidad|
|Chile|Reference|1|HTTP|P/N|Comparación y referencias|
|Chile|Responses|1|HTTP|P|Respuesta o lote|
|Chile|Rounding|1|HTTP|P/N L|Importes y fiscalidad|
|Chile|Rut|9|U|P/N|Identidad y vigencia|
|Chile|Schema|6|HTTP|N|XML, firma y privacidad|
|Chile|Secret|1|HTTP|P/N S|XML, firma y privacidad|
|Chile|Service|5|HTTP|P/N|Respuesta o lote|
|Chile|Signature|1|HTTP|P/N S|XML, firma y privacidad|
|Chile|Special|1|HTTP|P/N|Importes y fiscalidad|
|Chile|Ted|1|HTTP|P/N S|XML, firma y privacidad|
|Chile|Ticket|1|HTTP|P/N|Perfil, diagnóstico o contrato|
|Paraguay|AmbiguousResponse|1|HTTP|P/N L|Respuesta o lote|
|Paraguay|Comparisons|1|HTTP|P/N|Comparación y referencias|
|Paraguay|CreditLimit|1|HTTP|P/N L|Importes y fiscalidad|
|Paraguay|EventRequest|1|HTTP|P|Respuesta o lote|
|Paraguay|Exchange|3|HTTP|N|Importes y fiscalidad|
|Paraguay|GroupRules|11|HTTP|N|Importes y fiscalidad|
|Paraguay|Historical|1|HTTP|P/N L|Identidad y vigencia|
|Paraguay|Installments|1|HTTP|P/N|Importes y fiscalidad|
|Paraguay|InvalidField|62|HTTP|N|Perfil, diagnóstico o contrato|
|Paraguay|InvalidId|2|HTTP|N|Identidad y vigencia|
|Paraguay|ItemCurrency|1|HTTP|P/N|Importes y fiscalidad|
|Paraguay|MissingOperands|1|HTTP|N|Importes y fiscalidad|
|Paraguay|MixedLot|1|HTTP|P/N|Respuesta o lote|
|Paraguay|MultipleReferences|1|HTTP|P/N L|Comparación y referencias|
|Paraguay|Notes|5|HTTP|N|Comparación y referencias|
|Paraguay|OfficialId|1|U|P/N|Identidad y vigencia|
|Paraguay|Pair|4|HTTP|P/N|Comparación y referencias|
|Paraguay|Person|1|HTTP|P/N|Identidad y vigencia|
|Paraguay|Printed|1|HTTP|P/N|XML, firma y privacidad|
|Paraguay|Registry|1|U|P/N|Catálogo y contexto|
|Paraguay|ResponseObservation|1|HTTP|P|Respuesta o lote|
|Paraguay|Rounding|4|HTTP|P/N L|Importes y fiscalidad|
|Paraguay|Samples|7|HTTP|P/N|Perfil, diagnóstico o contrato|
|Paraguay|Search|7|HTTP|P|Catálogo y contexto|
|Paraguay|Security|1|HTTP|P/N S|XML, firma y privacidad|
|Paraguay|Series|3|HTTP|P/N|Identidad y vigencia|
|Paraguay|Signature|1|HTTP|P/N S|XML, firma y privacidad|
|Paraguay|SpecialTypes|1|HTTP|P|Perfil, diagnóstico o contrato|
|Paraguay|States|6|HTTP|P|Respuesta o lote|
|Paraguay|Tax|4|HTTP|P/N|Importes y fiscalidad|
|Paraguay|Unknown|1|HTTP|N L|Respuesta o lote|
|Paraguay|ValidUnsigned|6|HTTP|P|Identidad y vigencia|
|Paraguay|Version|1|HTTP|P/N L|Identidad y vigencia|
|Uruguay|Catalog|1|HTTP|P|Catálogo y contexto|
|Uruguay|Context|1|HTTP|P/N R|Respuesta o lote|
|Uruguay|Finding|18|HTTP|N|Perfil, diagnóstico o contrato|
|Uruguay|Foreign|1|HTTP|P/N|Importes y fiscalidad|
|Uruguay|Link|5|HTTP|P|Comparación y referencias|
|Uruguay|Local|11|HTTP|P/N|Perfil, diagnóstico o contrato|
|Uruguay|NoLink|3|HTTP|N|Comparación y referencias|
|Uruguay|PrintedQr|2|HTTP|P/N S|XML, firma y privacidad|
|Uruguay|Redaction|1|HTTP|P/N S|XML, firma y privacidad|
|Uruguay|Retention|1|HTTP|P/N|Importes y fiscalidad|
|Uruguay|SameNumberDifferentIssuer|1|HTTP|P/N L|Comparación y referencias|
|Uruguay|SignedReport|1|HTTP|P/N S|XML, firma y privacidad|
|Uruguay|SoapXmlData|1|HTTP|P/N S|XML, firma y privacidad|
|Xml|Amount|1|U|P|Importes y fiscalidad|
|Xml|Batch|1|HTTP|P R|Respuesta o lote|
|Xml|Credit|1|U|P R|Comparación y referencias|
|Xml|Hidden|1|HTTP|P/N S|XML, firma y privacidad|
|Xml|Invalid|3|HTTP|N S|XML, firma y privacidad|
|Xml|Missing|1|U|N|Comparación y referencias|
|Xml|Namespaces|1|U|P R|XML, firma y privacidad|
|Xml|Size|1|HTTP|N L S|XML, firma y privacidad|
|Xml|Swagger|1|HTTP|P|Perfil, diagnóstico o contrato|

## Calidad de las aserciones

ArgentinaTests.Read omite SafeXml a propósito. Combinar sus pruebas directas con integración evita perder diferencias por depuración. Amount prueba el margen y Association mezcla combinaciones positivas y negativas. IncorrectReference verifica el aviso pero permite filas independientes de una clave no coincidente. ParaguayTests.InvalidField excluye XSD y exige ruta, ChileTests.Diagnostic exige además gravedad. UruguayTests.Finding solo comprueba campo y Local comprueba tipo. Catalog y Context consolidan la interpretación E04 de la copia (TEST-001). Un recuento exacto es útil contra pérdidas accidentales y frágil al incorporar ediciones.

Los casos de ocultamiento comunes y nacionales se solapan con distinto alcance, por lo que no conviene suprimirlos automáticamente. La carga de fixtures depende de frontend/public/examples. Hay reemplazos literales sensibles al formato y certificados efímeros que usan UtcNow en Chile y Uruguay. Las pruebas no necesitan servicios tributarios externos. Fijar reloj para vigencia, verificar que cada mutación cambia el nodo pretendido y añadir casos con varios comprobantes de igual número.

smoke.mjs es una prueba de navegador independiente, sin contarla entre las 363. Incluye ejemplos por índice, búsqueda, errores, filtros, descarga, copia y ancho móvil. Cambiar el orden de Inicio puede romperla. Los errores de página se registran por consola. Conviene exigir ausencia de excepciones, comprobar pares repetidos en pantalla, visibilidad de estados indeterminados y reemplazo inválido.

## Cobertura por clase del backend

Tasas del paquete Api en el XML válido. Se listan clases por archivo con métodos instrumentados, sin volver a promediar clases parciales.

|Clase|Líneas %|Ramas %|
|---|---:|---:|
|ArcaComparator|90.38|80.30|
|Comparator|100.00|92.42|
|DgiComparator|100.00|89.47|
|SifenComparator|100.00|76.39|
|SiiFingerprint|25.00|100.00|
|SiiComparator|100.00|90.62|
|ArcaController|100.00|100.00|
|DgiController|100.00|100.00|
|SifenController|100.00|100.00|
|SiiController|100.00|100.00|
|XmlController|88.89|100.00|
|Argentina|97.96|87.50|
|Chile|100.00|84.48|
|Paraguay|100.00|85.71|
|Profile|25.00|0.00|
|Uruguay|100.00|87.27|
|ArcaReport|50.00|100.00|
|ArcaVoucher|50.00|100.00|
|Link|50.00|100.00|
|DgiReport|50.00|100.00|
|DgiDocument|50.00|100.00|
|Issue|55.88|100.00|
|Row|50.00|100.00|
|Report|72.22|100.00|
|Comparison|50.00|100.00|
|Upload|100.00|100.00|
|Pair|100.00|100.00|
|SifenReport|50.00|100.00|
|SifenResult|50.00|100.00|
|CdcPart|50.00|100.00|
|SifenDocument|68.00|100.00|
|SiiReport|50.00|100.00|
|SiiDocument|50.00|100.00|
|Document|50.00|100.00|
|Fields|100.00|100.00|
|Program|100.00|100.00|
|Analysis|100.00|95.00|
|Entry|50.00|100.00|
|Guide|50.00|100.00|
|CatalogData|50.00|100.00|
|CatalogItem|50.00|100.00|
|VoucherType|80.00|100.00|
|VatRules|50.00|100.00|
|AssociationGroup|50.00|100.00|
|AssociationRules|50.00|100.00|
|ArcaCatalog|100.00|100.00|
|ArcaXml|100.00|100.00|
|ArcaDocument|100.00|100.00|
|SiiCatalog|100.00|80.77|
|SiiResponses|94.12|84.29|
|SiiXml|100.00|95.24|
|SifenCatalog|100.00|100.00|
|SifenXml|100.00|87.50|
|DgiCatalog|100.00|78.85|
|DgiXml|100.00|96.15|
|ArcaArithmeticValidator|100.00|100.00|
|ArcaResponseValidator|86.96|90.32|
|AssociatedDocumentsValidator|97.87|83.96|
|VatConditionValidator|96.88|85.53|
|Arithmetic|85.71|71.43|
|SiiValidator · SiiAmounts|97.04|67.65|
|SiiValidator · SiiSpecialTax|92.00|66.07|
|SiiValidator · SiiValidator|99.29|71.90|
|SiiSecurity|90.24|76.11|
|SifenValidator · SifenAmounts|100.00|83.19|
|SifenValidator · SifenParties|100.00|69.85|
|SifenValidator · SifenPayments|100.00|81.45|
|SifenValidator · SifenValidator|98.72|90.62|
|SifenEnvelope|95.58|82.26|
|SifenResponses|90.32|83.33|
|SafeXml|96.55|92.50|
|DgiSecurity|96.70|72.92|
|DgiValidator|95.24|76.44|
|SifenCatalog.Publication|50.00|100.00|
|SifenCatalog.PublishedEntry|50.00|100.00|
|SifenCatalog.Registry|50.00|100.00|
|SiiSecurity.Local|100.00|50.00|
|SifenEnvelope.LocalSignature|100.00|50.00|
