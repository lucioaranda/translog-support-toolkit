# Argentina · expediente de reglas WSFEv1

## Fuentes consultadas

- [Índice de ARCA, servicios de factura electrónica](https://www.arca.gob.ar/ws/documentacion/ws-factura-electronica.asp). El enlace de WSFEv1 dirige al [Manual para el desarrollador, RG 4291, Proyecto FE v4.8](https://www.arca.gob.ar/ws/documentacion/manuales/manual-desarrollador-ARCA-COMPG.pdf), revisión 01/12/2026, 203 páginas. SHA-256 del PDF consultado `08b5250310ff9386b9fc6e7e6d220fe4b99c94878a43ce284a21653533ae55d7`. La URL puede cambiar de versión.
- [Manual v4.0 del 17/03/2025](https://www.afip.gob.ar/ws/documentacion/manuales/manual-desarrollador-ARCA-COMPG-v4-0.pdf), tabla final A/M, para interpretar documentos históricos. La revisión 4.1 del 01/12/2025 documenta el reemplazo de M por A con leyenda.
- [Tabla de tipos de comprobante de ARCA](https://www.arca.gob.ar/fe/documentos/TABLACOMPROBANTES.xls), última modificación interna del XLS 29/12/2025, SHA-256 `c85d211fabbf9a7cdeb6b180f44c900a00efcae4cd178e1a480b0a595aa2217e`. Se usan los nombres del XLS para los tipos enumerados por la validación 10007.
- [RG 5616/2024, texto original, art. 5 a)](https://www.argentina.gob.ar/normativa/nacional/norma-407369/texto) establece el cronograma de versión del servicio. El 15/04/2025 allí indicado no demuestra por sí solo desde cuándo se rechaza una omisión específica.
- [RG 4540/2019 actualizada, arts. 3 y 6](https://biblioteca.afip.gob.ar/dcp/REAG01004540_2019_07_31) y manual v4.8, historial v2.18, pp. 47, 50 y 61–69. Para las facturas de crédito electrónicas MiPyME se aplican las validaciones de FECAESolicitar del mismo manual.

No se consumen servicios de ARCA. Los enlaces en pantalla solo se abren por decisión del usuario.

## Catálogo y trazabilidad

En `backend/Catalogs/Argentina/arca-errors.json` hay 503 entradas con 496 identificadores distintos (439 registros de error y 64 de observación). Se transcribieron las tablas del PDF, con normalización de espacios y unión de filas cortadas entre páginas. Cada entrada indica su página inicial. Incluye infraestructura (21), CAE (39–76), ejemplo 1005 (85), CAEA y operaciones auxiliares (94–101, 122, 125, 129, 140–166, 190, 194) y parámetros IVA (202). El 10015 se conserva como extracto porque el texto se interrumpe en la página 42. El 15001 se mantiene para consultas históricas, fuera de vigencia según el manual. No se generan entradas a partir de menciones sin descripción en el historial. La cobertura no garantiza todos los mensajes que podría devolver producción.

Las categorías, causas posibles y recomendaciones de soporte son editoriales. La descripción de la validación procede del manual y se muestra separada de Msg. Para resolver códigos repetidos se usa la operación y, si hace falta, la gravedad. Err, Obs y Evt determinan el nivel del mensaje real, con independencia de la clasificación de referencia. El manual describe Evt sin enumerar una tabla de códigos de evento. Se preservan código y mensaje sin adjudicarles el significado de un error con el mismo número.

## Controles locales por código

Se cuentan 42 referencias distintas en los tres validadores de solicitudes, incluidas comprobaciones parciales y orientativas. Es una medida de cobertura, no una certificación de la implementación completa de cada código.

### IVA y documento (7)

- 10013, 10271 y 10272. La ausencia de DocTipo se señala en el resumen operativo cuando la clase exige CUIT. A, ALEY y M requieren 80. Desde la revisión 4.5 (02/07/2026), DocTipo 31 requiere hasta cuatro dígitos y condición 15. No se verifica si el emisor es una entidad financiera.
- 10242 y 10243. La tabla de la página 203 y FEParamGetCondicionIvaReceptor (200–202) respaldan los 11 identificadores y la matriz A/ALEY, B, C y 49. La matriz histórica A/M coincide con A/ALEY. No se infiere la situación fiscal real por CUIT.
- 10245 y 10246. Se usa CbteFch como aproximación a la versión de la solicitud. Antes del 06/04/2025 se omite la comprobación del campo. Desde su incorporación hasta la revisión 4.8, su ausencia genera una advertencia de transición. Desde el 01/12/2026 se señala un error local por la regla excluyente de la página 72. Ese corte técnico corresponde a la revisión que ajustó ambos códigos. Queda por verificar la fecha efectiva de activación del rechazo en cada ambiente y la fecha real de envío. Sin fecha válida se mantiene el error estructural anterior sin asignar código fiscal. Las respuestas no se someten a requisitos del pedido.

### Asociaciones (26)

- 10040, 10057–10060 y 10062. Tipos por grupo, estructura y presencia de Tipo, PtoVta y Nro, límites estrictos de la tabla (punto entre 1 y 99998, número entre 1 y 99999998), duplicados y autorreferencia. Las referencias especiales a remitos fuera de matriz se marcan para revisión por sus excepciones. Para tipos sin matriz se evita certificar compatibilidad.
- 10151, 10153, 10155–10159 y 10183. La nota FCE exige referencia individual, CUIT de 11 dígitos y fecha no posterior. Se contrasta el emisor si consta. Para opcional 22 con N se revisa una factura y con S el sentido de la anulación por clase. El dígito de CUIT se controla como advertencia técnica por módulo 11 con pesos 5,4,3,2,7,6,5,4,3,2,1. No prueba inscripción.
- 10196–10199 y 10203–10208. Para notas ordinarias se admite período o comprobante desde la vigencia del 01/07/2020. No se exige la asociación a una factura ordinaria. Período no habilitado para facturas ni FCE. Fechas obligatorias, válidas, posteriores al 01/01/2006, ordenadas y hasta la emisión inclusive.
- 10210 y 10213. Fecha asociada en AAAAMMDD. Una fecha posterior de otro mes en documentos ordinarios requiere confirmar cómo se autorizó el asociado antes de aplicar 10210.

### Importes (9)

- 10043–10047. Verificación de signo en ImpTotConc, ImpOpEx, ImpNeto, ImpTrib e ImpIVA. Un total negativo y valores no interpretables generan advertencias técnicas. El intérprete decimal admite signo inicial, punto y magnitud hasta 10²⁰.
- 10048. Total contra neto + IVA + tributos + exento + no gravado. Para C se usa neto + tributos. Se omite el caso especial 49 por depender del régimen del emisor.
- 10023, 10029 y 10061. Sumas del IVA, tributos y bases contra sus totales. Se excluye C de IVA y bases, y tipos 2, 3, 7, 8, 52 y 53 de la suma de bases. Se compara solo con todos los operandos. Margen de las páginas 44, 45, 49 y 50, con definiciones de la 202. Basta diferencia absoluta ≤ 0,01 por línea (una para ImpTotal) o relativa ≤ 0,01 % del importe declarado. Se usa decimal sin redondear los operandos ni reconstruir las tasas.

## Límites y actualización

La validación fiscal se aplica por FECAEDetRequest. FECAEDetResponse, FEDetResponse y ResultGet se leen como datos informativos. Los diagnósticos muestran rutas por nombre local e índices de recorrido. La comparación vincula por tipo, punto y número cuando hay varias facturas, sin afirmar existencia, saldo, rechazo ni autorización. Para unir valores enviados y observaciones se exige número único y cabeceras compatibles. Las diferencias de importe, moneda, cotización o condición necesitan revisión. La tabla estructural puede además mostrar diferencias esperables por el formato del documento.

Quedan pendientes la verificación de padrones, actividades, topes, saldos, cotizaciones, modalidad del punto de venta, padrón de remitos, percepciones especiales de 10209, fechas efectivas de cambios operativos y reglas históricas ajenas a los cortes indicados. CAEA se cubre como catálogo y lectura de mensajes, sin simular sus validaciones fiscales.

Para actualizar, comparar el hash y la revisión con el índice oficial. Modificar version, source, entries (code como texto, scope, level, category, fields, description y page) y guides por categoría. Conservar códigos repetidos de operaciones distintas. En voucher-types.json mantener name, group, kind y fce. En vat-conditions.json mantener names, allowed y las fechas ISO. En association-rules.json actualizar groups, special, cancellations y since. Para lógica nueva agregar un validador específico con enlace a su código, fuente y caso de prueba positivo y negativo. Reiniciar la API para recargar el catálogo y ejecutar las pruebas del README. No usar comprobantes reales como pruebas.

## Aplicación en 6B

WSFEv1 v4.8, FECAESolicitar, códigos 10037–10039 y 10119. La cotización de PES es 1. No se infiere el valor de la divisa. El 700 de CAEA (p. 141) no se aplica a CAE por ser único. Ver [criterios de identificación y asociación](../remediation/phase-6b/source-verification.md).
