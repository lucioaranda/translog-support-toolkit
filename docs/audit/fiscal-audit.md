# Auditoría fiscal y de fuentes

## Qué contiene realmente el catálogo

Recuento sobre los cuatro GET sin q y contraste con los JSON. La clave contextual de la tabla es el par código y scope. Las recomendaciones se contaron por cadena distinta. Error es la clasificación local del registro, no una decisión tributaria.

|Perfil|Entradas|Códigos|Pares|Niveles de catálogo|Consejos distintos|
|---|---:|---:|---:|---|---:|
|ARCA|503|496|502|439 error, 64 observación|14|
|SIFEN|570|509|509|555 error, 5 observación, 10 información|179|
|SII|95|59|95|64 error, 2 observación, 29 información|18|
|DGI|106|93|106|89 error, 13 advertencia, 4 información|8|

Son **1274 filas y 1157 claves sumadas por país**. Incluyen recepción, eventos descritos por perfiles, estados técnicos y comerciales, rechazos, observaciones, historia y 34 espacios E27–E60 de significado entre partes. No son 1157 errores ni reglas ejecutables. Los cuatro GET entregaron fuente en todas las filas. Cuatro entradas AR carecen de campo asociado. No se debe inventar una ruta para fallos de servicio. En PY, 569 representaciones Entry diferentes para 570 filas, con dos representaciones iguales de 1321 además de una tercera revisión. Sus fuentes permiten distinguirlas. En CL y UY no se repite el par código y ámbito. Los campos de UY proceden de Entry y la referencia API remite al esquema, no a una edición del mensaje funcional.

Para reproducir, agrupar la respuesta por entry.code, luego por entry.scope, contando aparte guide.recommendation y source. Comparar con GET filtrado, preservando ceros. AR y PY ignoran acentos y aplican prefijo numérico. SII y DGI usan Contains ordinal sin distinción de mayúsculas, ordenando primero el código exacto. Conservar el desconocido y la glosa. El texto de causa y guía es editorial. La guía de 2441 señala CDC, receptor y nominación, mientras que “contrastar el campo” aporta poco sin ruta, valor esperado y excepción. En UY, separar expresamente rechazo del organismo, decisión del receptor y acuerdo de partes. Una clasificación genérica de Error no describe todo lo anterior.

## Argentina · ARCA

El [índice oficial](https://www.arca.gob.ar/ws/documentacion/ws-factura-electronica.asp) separa WSFEv1 sin ítems, WSMTXCA con detalle y WSFEX para exportaciones. El WSDL consultado describe operaciones de CAE, CAEA, consulta y parámetros. No figura XSD de AR en el paquete. Se puede derivar validación estructural por operación y edición desde el contrato WSDL y sus tipos, con copia local fijada, pruebas de solicitud y respuesta SOAP y modo separado para fragmentos. No descargar esquemas al procesar XML. No aplicar reglas de ítems, WSFEX ni XMLDSig de otros países a WSFEv1.

Argentina.Inspect reconoce FECAEDetRequest, FECAEDetResponse, FEDetResponse y ResultGet, recupera cabecera y CUIT de Auth y preserva el resultado global y el individual. No valida exhaustivamente CantReg, correlatividad, pares CAE y vencimiento ni el ciclo CAEA. ArcaResponseValidator separa errores, observaciones y eventos, con ámbito CAEA según ancestros. La detección de ámbito no cubre explícitamente todas las etiquetas del catálogo, incluido sin movimiento. Véase FIS-AR-002.

36 tipos en voucher-types.json, con clases A, B, C, A con leyenda e interpretación histórica de M. VatConditionValidator contrasta DocTipo 80 en clases seleccionadas, la matriz del receptor y DocTipo 31 para fondos. CbteFch anterior al 06/04/2025 omite la condición, luego se advierte hasta 01/12/2026. Sin fecha se emite Error de estructura aun sin poder determinar vigencia. El manual v4.8 confirma 10246, pero su revisión no acredita por sí sola fecha de activación por ambiente. Tratar el corte como supuesto y conservar fecha de envío. Las reglas desde 02/07/2026 para fondos y el cambio de grupo de 01/12/2025 requieren mantener tablas históricas.

AssociatedDocumentsValidator aplica matriz por tipo, período desde la transición de 2020, duplicados, CUIT asociado, fechas, autorreferencias y restricciones específicas de cancelación MiPyME. Coteja período posterior a 01/01/2006, orden y emisión. No acredita padrón, deuda, aceptación de FCE o saldo previo. La ausencia de una matriz puede dar revisión. Una NC o ND parcial con diferencia no prueba error. FIS-AR-001 confirma un control local omitido. Cotización oficial 10119 y estado del contribuyente necesitan datos externos.

## Paraguay · DNIT / SIFEN

SifenXml y SifenValidator atienden 150, tipos 1, 4, 5, 6, 7, 9 y 10. Boletas 9 y 10 se limitan en Commercial y la remisión excluye campos comerciales. Una versión no identificada puede recibir suma orientativa, sin extrapolar reglas actuales. CDC de 44 posiciones coteja tipo, RUC, DV, establecimiento, expedición, número, contribuyente, fecha, emisión, seguridad y DV final. Convierte letras terminales a valores decimales y usa pesos 2–11. dCodSeg es segmento del CDC, distinto del CSC del QR. Formato, fecha inicial de timbrado y fecha de firma no prueban habilitación real.

Parties distingue contribuyente, persona, innominado, extranjero y B2F. Aplica cambios desde 27/09/2024 y umbral de 7 000 000 PYG desde 2025 con excepciones. Contrastar contra padrón, tablas territoriales y edición. La NT 28 modifica longitudes y condiciones. El XSD permite cDisRec y dDesDisRec opcionales, la condición entre ambos requiere lógica adicional (FIS-PY-001). La NT 13 confirma el divisor de IVA parcial y la fecha de producción usada. No atribuir vigencia uniforme a todas las notas ni seleccionar la última por orden (FIS-PY-002).

Payments distingue contado, crédito, entrega inicial, plazo y cuotas. Si falta dMonEnt, incluso admitido con cardinalidad 0–1 en MT E645, la suma de cuotas puede quedar sin comprobar. En copia de py-factura con operación 2, sin gPaConEIni y con plan 2 y una cuota PYG de 1 frente a 220, no hubo aviso de diferencia. Se registra la omisión. No asignar cero sin confirmar la semántica. Monedas distintas quedan sin conciliar. No se identificó cálculo general de recargos aparte de conceptos concretos como comisión. Las referencias impresas y electrónicas tienen controles separados. SifenResponses distingue lote 0300/0361/0362, evento 0600, documento y contradicciones. No consultar automáticamente estados o plazos. QR y firma se detallan en seguridad.

## Chile · SII

Los doce tipos de SiiValidator son 33, 34, 39, 41, 43, 46, 52, 56, 61, 110, 111 y 112. Se controla RUT módulo 11 con K, folio positivo, emisor, receptor, giro, actividad y fechas. Boletas con código interno y RUT genérico requieren contexto y umbral UF. En exportación se revisan receptor, moneda, aduana, flete, pesos y bultos. Las boletas de honorarios requieren contrato y perfil independiente antes de poder evaluarse.

Stamp coteja CAF, emisor, tipo, fecha y rango. TED compara DD, total, textos truncados y hora. El folio en rango no confirma autorización. FRMT y FRMA tienen alcances distintos (FIS-CL-001). En SetDTE se cotejan carátula y subtotales. SiiResponses separa recepción técnica, recepción de envío, recepción de DTE, resultado comercial, consultas de envío y documento. Mantener TRACKID separado de folio y códigos auxiliares del estado principal. No confundir aceptación de transporte con aceptación comercial.

References examina secuencia, CodRef, repetición, autorreferencia, fecha y familia nacional/exportación. Compras 46 tratan retención total y determinados códigos parciales. Liquidación 43 y guía 52 omiten totales sujetos a modalidad. Para adicionales específicos, SiiSpecialTax aplica revisión orientativa de componentes y desglose según instructivo de junio de 2026. No se comprobó su calendario para todo documento histórico. En productos repetidos el agrupamiento puede ocultar cambios (CMP-001).

## Uruguay · DGI

El [índice oficial](https://www.efactura.dgi.gub.uy/principal/ampliacion_de_contenido/documentos-de-interes?es) muestra como publicados en testing y producción CFE 25.2, Sobre 05, Reporte 13.2, Mensajes 19, CAE 05 y XSD 1.44.2. Se consultaron los textos de [CFE 25.2 del 28/04/2026](https://www.efactura.dgi.gub.uy/files/formato_cfe_v25-2-pdf?es), [Mensajes 19 del 25/11/2025](https://www.efactura.dgi.gub.uy/files/formato_mensajes_respuesta_v19-pdf?es) y [Reporte 13.2 del 30/06/2023](https://www.efactura.dgi.gub.uy/files/formato_reporte_cfe_v13_2-pdf?es). Fecha del documento y publicación efectiva son datos diferentes. Sigue sin comprobarse identidad binaria contra el [ZIP de DGI](https://www.efactura.dgi.gub.uy/files/xsds_fe_1_44_2-zip?es).

### Conflicto de interpretación reproducido

|Motivo|Aplicación y anotaciones locales|Mensaje v19 §§4.2–4.3|
|---|---|---|
|E02|Falta detalle|Ya registrado|
|E03|Ya registrado|Tipo o número frente al CAE|
|E04|Tipo o número frente al CAE|Firma electrónica inválida|
|E05|Firma|Validaciones de formato|
|E07 DGI|Fecha y hora no válidas|Fecha de firma frente a fecha CAE|
|E20 y E21 comerciales|Precios o condiciones y plazos|Orden de compra vencida y mercadería en mal estado|
|S01–08 y S20|Enumerados sin glosa asociada|Tabla 4.2 distingue formato, RUC, certificado, cantidad, tamaño y duplicación, entre otros|

Analizar uy-rechazado.xml reproduce el consejo de CAE para E04. UruguayTests.Catalog y Context afianzan ese significado. Conservar glosa original, remitente y edición. La discrepancia con el PDF publicado está confirmada. El comportamiento de cada sistema emisor histórico requiere acuses etiquetados. La selección por intervalo E20–60 no resuelve por sí sola los códigos compartidos por receptor y DGI. Revisar también ObsCFC y la atribución de causas por código sin ámbito.

DgiValidator reconoce 42 entradas de tipo, incluidas contingencias, valida serie, número, CAE, rango, vencimiento, razón social y algunos tipos de receptor. El DV usa ponderadores de fuente secundaria y debe seguir siendo orientativo. TpoMoneda acepta tres mayúsculas y requiere cambio positivo fuera de UYU, sin lista histórica completa. No confirmar autorización o tipo especial solo por número en rango. Las incidencias fiscales de Flag se emiten como advertencias incluso ante fallos deterministas.

El recuento de líneas y MontoItem no concilian bases por indicador (FIS-UY-002). Hay límites parciales de retenciones, percepciones, e-Resguardo, exportaciones y contingencia. Validar modalidad de precios, códigos y crédito fiscal antes de ampliar. Las referencias individuales comprueban identidad, duplicados y fecha. IndGlobal omite resolución individual, y varias referencias requieren revisión. Los reportes diarios no concilian todos los intervalos (FIS-UY-003). Las firmas dentro del sobre se informan sin verificación.

## Registro aritmético

Todos los cálculos siguientes son los observados en código. La columna de referencia indica la base a contrastar, no una certificación de la fórmula. El nombre final identifica métodos de la suite del país. Los importes usan decimal y cultura invariante con punto, sin separadores de miles. Un ajuste explícitamente inválido no debe desaparecer al convertir a cero.

|Perfil y campo|Operación implementada|Precisión, ausencia y excepción|Referencia y prueba|
|---|---|---|---|
|AR solicitud · ImpTotal|ImpTotConc + ImpOpEx + ImpNeto + ImpTrib + ImpIVA. C solo neto y tributos.|Margen máximo entre 0,01 y valor absoluto declarado × 0,0001. Sin suma si falta operando, tipo 49 omitido por régimen.|v4.8 10048 confirmado, Amount|
|AR IVA y tributos|Suma Importe por AlicIva y Tributo. BaseImp contra ImpNeto.|0,01 × cantidad o 0,01 % del declarado, el mayor. Sin detalle no ejecuta. C omite IVA y 2, 3, 7, 8, 52, 53 omiten base. Negativos por 10043–47, total negativo orientativo.|10023, 10029, 10061. Amount. Confirmar criterio por cada agregado.|
|PY DE · bruto y neto|Cantidad × precio y cantidad × (precio − descuentos unitario y global − anticipos unitario y global). Autofactura usa bruto.|Suma nullable. Porcentajes contra descuento × 100 / precio solo con precio positivo, margen 0,8.|MT E721 y EA, 1853, 1859, 1861–62. InvalidField y MissingOperands|
|PY bases e IVA|D = 10000 + tasa × proporción. Base gravada = 100 × neto × proporción / D. Exenta parcial = 100 × neto × (100 − proporción) / D. Liquidación = base declarada × tasa / 100.|Tasas 5 y 10, exonerado 2 y exento 3 a cero, parcial 4. Desde 17/06/2023 para bases. Sin tasa o proporción se interrumpe. D positivo por dominio.|NT 13 §1, Tax e Historical|
|PY grupo F|dTotOpe = exento + exonerado + sub5 + sub10. Parcial suma base y liquidación al grupo gravado. Descuentos y anticipos por cantidad. General = operación − redondeo + comisión.|Autofactura suma ítems. Para PYG entero se revisa residuo módulo 50 si se declaró redondeo positivo. Faltantes propagan omisión.|MT F y NT 13, GroupRules y Rounding|
|PY IVA, cambio y cuotas|IVA5 + IVA10 − liquidaciones totales 5 y 10 + IVAComi. Base total suma ambos grupos. Cambio global × total o suma de conversiones por ítem. Cuotas + entrega contra total.|Check redondea a 8 posiciones alejando mitades. Enteros PYG exactos, 0,5 en divisa reconocida o con fracción. Pagos comparados directamente. Confirmar aplicación fuera del grupo F, especialmente por ítem.|MT pp. 82–105, Exchange, ItemCurrency e Installments|
|CL DTE · MontoItem|Cantidad × precio − descuento + recargo. Porcentaje sobre producto. Valor explícito prevalece. Ajustes globales secuenciales por grupo.|Mitades alejadas, 0 decimales nacional y 4 exportación. Diferencia hasta 1 o 0,0001 es aviso. Texto NC o IndExe 4/5 espera cero. Ausencia de base deja Skipped.|DTE 2.2, boleta 4.2. Gross, Global, Rounding|
|CL IVA y total|Neto × tasa / 100. Neto + IVA + exento + adicionales − retenciones. Exento o exportación sin neto e IVA usa exento + delta.|19 orientativo desde 01/10/2003. Sin tasa se omite. Códigos sin fórmula y campos especiales anulan delta. 43 y 52 salen antes.|DTE, Circular 47. History, Amounts y Mixed|
|CL compra y especiales|46 con 15 único compara retención con IVA. IVANoRet = IVA − retenido. Para 28, 35, 51 y 52 suma fijo y variable y agrega por código.|Faltantes de desglose se advierten. Alcance orientativo, sin recalcular tasas externas.|Instructivo junio 2026. Special y PartialRetention|
|CL pagos y exportación|Período = total + no facturable. A pagar = período + saldo anterior. Insoluto frente a pagos y total − cancelado. Conversión a CLP = total o exento × cambio. Bultos por suma.|Sin cambio positivo no convierte. Round depende de exportación incluso al expresar CLP. Validar escala del destino con muestras. Conversión nacional secundaria omitida.|DTE 2.2 OtraMoneda. Payment y Customs|
|UY ítem y retención|Cantidad × precio − DescuentoMonto + RecargoMnt. Sujeto × tasa / 100 frente a ValRetPerc.|0,01 absoluto. Ajustes ausentes cero salvo porcentajes positivos sin monto. Limita cantidad a 10¹⁰ y precio a 10¹⁵. Tasa de retención en [0,1000).|CFE B24 y retenciones. Finding y Retention|
|UY IVA, retenciones y total|Base × tasa / 100. Total suma A112–118 y A121–123 presentes. A125 suma ValRetPerc salvo 2181, que agrupa en créditos.|Tasas 22 y 10 desde 01/10/2011. Base cero salta el cálculo. Pares positivos incompletos avisan. Sin componentes no suma. Margen 0,01 local.|CFE A116–125.1 y tabla B. Finding y Retention|
|UY MntPagar|Total + MontoNF + MntTotRetenido. Ausentes opcionales a cero.|Excluye 151–153 y 251–253. Si resultado negativo y declarado cero omite. A130 distingue retención restada en e-Boleta de entrada según A10. Falta probar esa rama.|CFE A130. Local solo acredita tipo.|

ArcaArithmeticValidator limita magnitud a 10²⁰, DgiXml a 10¹⁷ y SiiXml a menos de 10¹⁸. SifenValidator.Num acepta hasta 15 enteros y 8 fraccionarios sin signo. Chile y Paraguay capturan OverflowException en cálculos comerciales. Arithmetic.Check genérico limita a 10²⁴ y omite campos ausentes. Mantener políticas de magnitud, división y signo por campo. Añadir casos en ambos lados de cada tolerancia, números con coma, negativos y mezcla de ausencias y ceros. No aplicar una tolerancia regional única.

## Fuentes y trazabilidad

Consulta el 21/12/2026 UTC según el entorno. Se enumeran las URLs únicas de los cuatro expedientes, más el portal gub.uy y el WSDL. Los tres PDF DGI y el índice comprobados arriba complementan la tabla. Cada enlace de expediente identifica la ficha local con versión, fecha, páginas, uso y hashes previos. ND indica publicación o vigencia no establecida. Fechas de edición y producción declarada no prueban la fecha de activación de una regla específica.

La consulta directa al origen fiscal falló desde el proxy. Se cotejaron textos extraídos por TinyFish. “Oficial” indica acceso al documento o índice del organismo, con revisión selectiva de contenido. No garantiza autenticidad binaria o revisión exhaustiva de cada renglón. Los XML recuperados como texto parcial requieren contraste binario. Una URL inaccesible desde esta red no se clasifica automáticamente como rota.

|Ficha|Documento y edición o fecha disponible|Acceso y procedencia|Aplicación|Producción o vigencia|
|---|---|---|---|---|
|[AR · ARCA/AFIP L5](../argentina/official-sources.md#L5)|[Servicios](https://www.arca.gob.ar/ws/documentacion/ws-factura-electronica.asp)|Oficial · texto consultado|Delimitación|ND|
|[AR · ARCA/AFIP L5](../argentina/official-sources.md#L5)|[WSFEv1 4.8 · 01/12/2026](https://www.arca.gob.ar/ws/documentacion/manuales/manual-desarrollador-ARCA-COMPG.pdf)|Oficial · texto consultado|CAE y CAEA|ND|
|[AR · ARCA/AFIP L6](../argentina/official-sources.md#L6)|[Manual 4.0 · 17/03/2025](https://www.afip.gob.ar/ws/documentacion/manuales/manual-desarrollador-ARCA-COMPG-v4-0.pdf)|Oficial histórica · consultada|Historia M|ND|
|[AR · ARCA/AFIP L7](../argentina/official-sources.md#L7)|[Tabla comprobantes · modificación 29/12/2025](https://www.arca.gob.ar/fe/documentos/TABLACOMPROBANTES.xls)|Binario sin lectura fiable|Clases|ND|
|[AR · ARCA/AFIP L8](../argentina/official-sources.md#L8)|[RG 5616/2024](https://www.argentina.gob.ar/normativa/nacional/norma-407369/texto)|Pendiente de confirmación|Condición IVA|ND|
|[AR · ARCA/AFIP L9](../argentina/official-sources.md#L9)|[RG 4540/2019](https://biblioteca.afip.gob.ar/dcp/REAG01004540_2019_07_31)|Oficial · texto consultado|Notas|ND|
|[CL · SII L7](../chile/official-sources.md#L7)|[DTE 2.2 · 10/07/2019](https://www.sii.cl/factura_electronica/factura_mercado/formato_dte.pdf)|Oficial · texto consultado|Detalle e IVA|ND|
|[CL · SII L8](../chile/official-sources.md#L8)|[Boleta 4.2 · 08/09/2025](https://www.sii.cl/factura_electronica/factura_mercado/formato_boleta_electronica.pdf)|Oficial · texto consultado|Indicadores|ND|
|[CL · SII L9](../chile/official-sources.md#L9)|[Emisión · 28/10/2021](https://www.sii.cl/factura_electronica/factura_mercado/instructivo_emision.pdf)|Oficial · texto consultado|CAF y TED|ND|
|[CL · SII L10](../chile/official-sources.md#L10)|[Circular 47/2003](https://www.sii.cl/documentos/circulares/2003/circu47.htm)|Oficial histórica · consultada|Tasa IVA|01/10/2003|
|[CL · SII L11](../chile/official-sources.md#L11)|[Validaciones · junio 2026](https://www.sii.cl/servicios_online/docs/instructivo_sobre_validaciones_dte.pdf)|Oficial · texto consultado|Combustibles|ND|
|[CL · SII L12](../chile/official-sources.md#L12)|[Honorarios](https://www.sii.cl/boleta_honorarios/ayuda.htm)|Oficial · texto consultado|Evaluación futura|ND|
|[CL · SII L13](../chile/official-sources.md#L13)|[Índice XML](https://www.sii.cl/servicios_online/3532-formato_xml-3811.html)|Oficial · texto consultado|Perfiles|ND|
|[CL · SII L21](../chile/official-sources.md#L21)|[Envío 1.5 · 31/10/2003](https://www.sii.cl/factura_electronica/factura_mercado/envio.pdf)|Oficial histórica · consultada|Recepción|ND|
|[CL · SII L22](../chile/official-sources.md#L22)|[Estado envío 1.10 · 08/11/2004](https://www.sii.cl/factura_electronica/factura_mercado/estado_envio.pdf)|Oficial histórica · consultada|QueryEstUp|ND|
|[CL · SII L23](../chile/official-sources.md#L23)|[Estado DTE 1.10 · 22/12/2010](https://www.sii.cl/factura_electronica/factura_mercado/estado_dte.pdf)|Oficial histórica · consultada|QueryEstDte|ND|
|[CL · SII L24](../chile/official-sources.md#L24)|[Intercambio 1.0 · 13/04/2005](https://www.sii.cl/factura_electronica/factura_mercado/formato_ic.pdf)|Oficial histórica · consultada|Comercial|ND|
|[CL · SII L32](../chile/official-sources.md#L32)|[schema_dte.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_dte.zip)|Índice oficial, ZIP pendiente|Esquemas|ND|
|[CL · SII L33](../chile/official-sources.md#L33)|[schema_envio_bol.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_envio_bol.zip)|Índice oficial, ZIP pendiente|Esquemas|ND|
|[CL · SII L35](../chile/official-sources.md#L35)|[schema19983.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema19983.zip)|Índice oficial, ZIP pendiente|Esquemas|ND|
|[CL · SII L38](../chile/official-sources.md#L38)|[schema_resp.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_resp.zip)|Índice oficial, ZIP pendiente|Esquemas|ND|
|[CL · SII L39](../chile/official-sources.md#L39)|[schema_ic.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_ic.zip)|Índice oficial, ZIP pendiente|Esquemas|ND|
|[PY · DNIT L3](../paraguay/official-sources.md#L3)|[Documentación técnica](https://www.dnit.gov.py/web/e-kuatia/documentacion-tecnica)|Oficial · texto consultado|MT y notas|ND|
|[PY · DNIT L5](../paraguay/official-sources.md#L5)|[MT 150 · 10/09/2019](https://www.dnit.gov.py/documents/20123/420592/Manual+T%C3%A9cnico+Versi%C3%B3n+150.pdf/e706f7c7-6d93-21d4-b45b-5d22d07b2d22?t=1687362295907)|Oficial · texto consultado|DE, CDC, IVA y pagos|ND|
|[PY · DNIT L6](../paraguay/official-sources.md#L6)|[Dígito verificador](https://www.dnit.gov.py/documents/44828/0/D%C3%ADgito+Verificador.pdf/252102b9-36ee-af76-5b3f-73c531577ae3?t=1788895075393)|Oficial · texto consultado|DV|ND|
|[PY · DNIT L11](../paraguay/official-sources.md#L11)|[MT 150 · NT 1 · 14-10-2019](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_001_MT_V150.pdf/c4d2ab8e-632b-dc8f-d3f6-6a144a3a3d9c?t=1687364545680)|Oficial · texto consultado|Importes e impuestos, Precios y descuentos, Timbrado y numeración|ND|
|[PY · DNIT L12](../paraguay/official-sources.md#L12)|[MT 150 · NT 2 · 16/07/2020](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_002_MT_V150.pdf/b3656789-f42a-e578-4141-45046e452f41?t=1687364545841)|Oficial · texto consultado|Receptor e identificación|ND|
|[PY · DNIT L13](../paraguay/official-sources.md#L13)|[MT 150 · NT 3 · 18/11/2020](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_003_MT_V150.pdf/dd4689ee-164a-29b3-9c3f-44cbef55bcf5?t=1687364545998)|Oficial · texto consultado|Receptor e identificación|ND|
|[PY · DNIT L14](../paraguay/official-sources.md#L14)|[MT 150 · NT 4 · 29/12/2020](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_004_MT_V150.pdf/97868c1a-ef6f-af63-025b-515e9564997e?t=1687364546153)|Oficial · texto consultado|Emisor y RUC|ND|
|[PY · DNIT L15](../paraguay/official-sources.md#L15)|[NT 5 · 09/02/2021](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_005_MT_V150.pdf/098e75de-e878-7bcd-49ec-55c33a45a0a7?t=1687364546324)|Oficial · texto consultado|Revisión MT|ND|
|[PY · DNIT L16](../paraguay/official-sources.md#L16)|[MT 150 · NT 6 · 25/03/2021](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_006_MT_V150+.pdf/9554f3e6-ffb6-17b6-bd53-4e4c87a8800d?t=1687364546470)|Oficial · texto consultado|Operación|ND|
|[PY · DNIT L17](../paraguay/official-sources.md#L17)|[NT 7 · 01/02/2022](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_007_MT_V150.pdf/d6b31757-8906-a326-4e92-f9ec4b5d7706?t=1687364546603)|Oficial · texto consultado|Revisión MT|ND|
|[PY · DNIT L18](../paraguay/official-sources.md#L18)|[NT 8 · 21/09/2021](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_008_MT_V150.pdf/81fba389-0f27-e757-88c3-ec7b3dbab90b?t=1687364546734)|Oficial · texto consultado|Revisión MT|ND|
|[PY · DNIT L19](../paraguay/official-sources.md#L19)|[NT 9 · 09/09/2021](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_009_MT_V150.pdf/c268a447-11e3-ee1e-b4d5-8d83dd408401?t=1687364546900)|Oficial · texto consultado|Revisión MT|ND|
|[PY · DNIT L20](../paraguay/official-sources.md#L20)|[MT 150 · NT 10 · 04/02/2022](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_010_MT_V150.pdf/d64a693b-6c63-86e1-ec6a-d4fe5ec4eeea?t=1687364547196)|Oficial · texto consultado|Documentos asociados, Emisor y RUC, Receptor e identificación|ND|
|[PY · DNIT L21](../paraguay/official-sources.md#L21)|[MT 150 · NT 11 · 20/10/2022](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_011_MT_V150.pdf/faada1a3-f158-90fe-795a-c7f30e61fb84?t=1687364547032)|Oficial · texto consultado|Consulta de RUC|ND|
|[PY · DNIT L22](../paraguay/official-sources.md#L22)|[MT 150 · NT 12 · 21/02/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_012_MT_V150.pdf/28807b7c-a7ee-9033-ab3f-75a0fcd52091?t=1687364547383)|Oficial · texto consultado|Operación|ND|
|[PY · DNIT L23](../paraguay/official-sources.md#L23)|[MT 150 · NT 13 · 20/03/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_013_MT_V150.pdf/ba73ec3b-5901-ae28-5d8c-9bed5632ab89?t=1687364547529)|Oficial · texto consultado|Bases e IVA parcial|17/06/2023|
|[PY · DNIT L24](../paraguay/official-sources.md#L24)|[MT 150 · NT 14 · 20/03/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_014_MT_V150X.pdf/dbbb0294-8678-357a-1657-bcd0318077f9?t=1706200657282)|Oficial · texto consultado|Eventos|08/08/2023|
|[PY · DNIT L25](../paraguay/official-sources.md#L25)|[MT 150 · NT 15 · 14/08/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_015_MT_V150.pdf/f7f54b14-d4a8-d7c1-0549-804da511187e?t=1692655153604)|Oficial · texto consultado|Documentos asociados|21/09/2023|
|[PY · DNIT L26](../paraguay/official-sources.md#L26)|[MT 150 · NT 16 · 14/08/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_016_MT_V150.pdf/fbb16776-262b-7330-e609-f509304413d4?t=1692977785955)|Oficial · texto consultado|Firma digital|22/09/2023|
|[PY · DNIT L27](../paraguay/official-sources.md#L27)|[MT 150 · NT 17 · 14/08/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_017_MT_V150.pdf/6e3ccc6a-49eb-96fd-b2b6-86405bb2c4c5?t=1692977786216)|Oficial · texto consultado|Receptor e identificación|25/08/2023|
|[PY · DNIT L28](../paraguay/official-sources.md#L28)|[MT 150 · NT 18 · 17/11/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_018_MT_V150-+Junio.pdf/2ace18c4-5c03-c339-7f5c-bed6d5b5eb5e?t=1717710699642)|Oficial · texto consultado|Eventos, Operación|08/01/2024|
|[PY · DNIT L29](../paraguay/official-sources.md#L29)|[MT 150 · NT 19 · 17/11/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_019_MT_V150.pdf/23bd2a28-9449-f31d-3d46-7f037706880d?t=1700253533804)|Oficial · texto consultado|Eventos, Firma digital|31/01/2024|
|[PY · DNIT L30](../paraguay/official-sources.md#L30)|[MT 150 · NT 20 · 17/11/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_020_MT_V150.pdf/f9a47078-748e-db87-bf2f-e6826ef048b9?t=1700253534040)|Oficial · texto consultado|Receptor e identificación|31/01/2024|
|[PY · DNIT L31](../paraguay/official-sources.md#L31)|[MT 150 · NT 21 · 29/12/2023](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_021_MT_V150+30.12.24.pdf/ab12f22b-42a2-9bd4-e3a0-7141d9e4b8d0?t=1735592286335)|Oficial · texto consultado|Receptor e identificación|01/01/2024|
|[PY · DNIT L32](../paraguay/official-sources.md#L32)|[MT 150 · NT 22 · 09/02/2024](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_022_MT_V150.pdf/c7795a15-03be-caac-b664-692853c0f442?t=1709739358545)|Oficial · texto consultado|Operación|09/02/2024|
|[PY · DNIT L33](../paraguay/official-sources.md#L33)|[MT 150 · NT 23 · 27/08/2024](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_023_MT_V150.pdf/9580922b-5dd5-60f9-4857-ae66a757898f?t=1724967650006)|Oficial · texto consultado|Documentos asociados, Receptor e identificación|27/09/2024|
|[PY · DNIT L34](../paraguay/official-sources.md#L34)|[MT 150 · NT 24 · 17/12/2024](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_024_MT_V150.pdf/8f8c0fc6-ee49-74b6-469d-0f79c18065ed?t=1734614145050)|Oficial · texto consultado|Receptor e identificación|01/01/2025|
|[PY · DNIT L35](../paraguay/official-sources.md#L35)|[MT 150 · NT 25 · 23/04/2024](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_025_MT_V150.pdf/c6ad5e7d-bf0a-2be9-e5a0-a2a948ea1bc1?t=1745856915027)|Oficial · texto consultado|Eventos|28/04/2025|
|[PY · DNIT L36](../paraguay/official-sources.md#L36)|[MT 150 · NT 26 · 06/06/2025](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_026_MT_V150.pdf/605010d6-22fe-b732-24ab-c6e9d7868b4f?t=1749487559733)|Oficial · texto consultado|Factura electrónica, Productos y servicios|16/06/2025|
|[PY · DNIT L37](../paraguay/official-sources.md#L37)|[NT 27 · 09/03/2026](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_027_MT_V150.pdf/e5376c97-64cf-3fe0-e962-b6f22c8c207a?t=1773076266295)|Oficial · texto consultado|Nominación e identificación del receptor|09/03/2026|
|[PY · DNIT L38](../paraguay/official-sources.md#L38)|[NT 28 · 04/12/2026](https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_028_MT_V150.pdf/7f591bc6-6c18-4dde-bd80-bd400a0b14d9?t=1797598167741)|Oficial · texto consultado|Descripciones territoriales|04/12/2026|
|[PY · DNIT L46](../paraguay/official-sources.md#L46)|[DE_Types_v150.xsd](https://ekuatia.set.gov.py/sifen/xsd/DE_Types_v150.xsd)|Oficial · extracción parcial|Esquemas|ND|
|[PY · DNIT L47](../paraguay/official-sources.md#L47)|[DE_v150.xsd](https://ekuatia.set.gov.py/sifen/xsd/DE_v150.xsd)|Oficial · extracción parcial|Esquemas|ND|
|[PY · DNIT L48](../paraguay/official-sources.md#L48)|[Departamentos_v141.xsd](https://ekuatia.set.gov.py/sifen/xsd/Departamentos_v141.xsd)|Oficial · extracción parcial|Esquemas|ND|
|[PY · DNIT L49](../paraguay/official-sources.md#L49)|[Monedas_v150.xsd](https://ekuatia.set.gov.py/sifen/xsd/Monedas_v150.xsd)|Oficial · extracción parcial|Esquemas|ND|
|[PY · DNIT L50](../paraguay/official-sources.md#L50)|[Paises_v100.xsd](https://ekuatia.set.gov.py/sifen/xsd/Paises_v100.xsd)|Oficial · extracción parcial|Esquemas|ND|
|[PY · DNIT L51](../paraguay/official-sources.md#L51)|[Unidades_Medida_v141.xsd](https://ekuatia.set.gov.py/sifen/xsd/Unidades_Medida_v141.xsd)|Oficial · extracción parcial|Esquemas|ND|
|[PY · DNIT L52](../paraguay/official-sources.md#L52)|[siRecepDE_v150.xsd](https://ekuatia.set.gov.py/sifen/xsd/siRecepDE_v150.xsd)|Oficial · extracción parcial|Esquemas|ND|
|[PY · DNIT L53](../paraguay/official-sources.md#L53)|[xmldsig-core-schema.xsd](https://ekuatia.set.gov.py/sifen/xsd/xmldsig-core-schema.xsd)|Oficial · extracción parcial|Esquemas|ND|
|[UY · DGI L3](../uruguay/official-sources.md#L3)|[Portal eFactura](https://www.efactura.dgi.gub.uy/)|Oficial · texto consultado|Publicaciones|ND|
|[UY · DGI L3](../uruguay/official-sources.md#L3)|[factible 773550d](https://github.com/olagopirez/factible/tree/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec)|Copia trazable · página GitHub|Procedencia|ND|
|[UY · DGI L7](../uruguay/official-sources.md#L7)|[CFE 25-2 · 28/04/2026](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/Formato_CFE_v25-2.pdf)|Copia trazable · página GitHub|Totales y campos|Edición publicada, fecha ND|
|[UY · DGI L8](../uruguay/official-sources.md#L8)|[XSD 1.44.2](https://github.com/olagopirez/factible/tree/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/xsd)|Copia trazable · página GitHub|Validación|Edición publicada, fecha ND|
|[UY · DGI L9](../uruguay/official-sources.md#L9)|[Recepción 1.1 · 23/05/2013](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/ws-externos-recepcion.pdf)|Copia trazable · página GitHub|SOAP histórico|ND|
|[UY · DGI L10](../uruguay/official-sources.md#L10)|[Consulta 1.9 · 13/05/2024](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/ws-externos-consultas.pdf)|Copia trazable · página GitHub|Estados|ND|
|[UY · DGI L11](../uruguay/official-sources.md#L11)|[UruFactura acd87ff](https://github.com/MathiasGonzalez/UruFactura/blob/acd87ff41e9ac75c238d2ae8d941185082438d71/src/UruFactura/Rut.cs)|Secundaria · página GitHub|DV de RUT|ND|
|[UY · DGI L13](../uruguay/official-sources.md#L13)|[dgi-simulador 64ec548](https://github.com/MathiasGonzalez/dgi-simulador/tree/64ec548753425ad581ad30a83369515a3fff21ee/src/DgiSimulador/Esquemas)|Copia trazable · página GitHub|Cotejo|ND|
|[UY · DGI L3](../uruguay/official-sources.md#L3)|[Portal gub.uy](https://www.gub.uy/direccion-general-impositiva/)|Oficial · texto consultado|Acceso|ND|
|AR · ARCA/AFIP|[WSDL WSFEv1](https://servicios1.afip.gov.ar/wsfev1/service.asmx?WSDL)|Oficial · texto consultado|Operaciones|ND|

### Control de integridad documental

Se calculó SHA-256 sobre cada XSD versionado y se buscó el valor en los manifiestos. Coincidieron los 28. Esto comprueba consistencia interna. No se conservaron binarios del proveedor en el repositorio de auditoría. La extracción de texto no permite obtener el hash del original. Las respuestas HTML de GitHub no constituyen copias binarias del PDF o XSD. Sus hashes de transporte sirven únicamente para identificar la captura temporal de esta corrida.

|Ruta desde backend/Schemas|SHA-256 local|
|---|---|
|Chile/DTE_v10.xsd|`85518401b7dddac1bc0b7b99646a1ce353a4afa645344ea5f10af3a2e6676b37`|
|Chile/EnvioBOLETA_v11.xsd|`e0fbbaf70b0ac8ea2c0ac2310edac41bdd3773cef20fccf6d97e5b92ebeedaa9`|
|Chile/EnvioDTE_v10.xsd|`33ea8dd38c895c359dddbcd21feb5acf8a4717f7f67524a6b0dd9a83d76920eb`|
|Chile/EnvioRecibos_v10.xsd|`876865a1eb60def5c0109f9568ef4b6dca9301143efcbc727ab4ccc001f604e3`|
|Chile/Recibos/SiiTypes_v10.xsd|`fb1e48eaff85b6f561348f363c6828cc62867b4dceb5d44c6f852a0c0f53b598`|
|Chile/Recibos_v10.xsd|`20eaf6f76fa966b90bf2a7bd17f8b373a7fcb6c60f97aae11377cb2999c57605`|
|Chile/RespSII_v10.xsd|`4c64489e615bc5def37f00c3f1b10f7c532fddd4c551a5f20118f7b6a03068a3`|
|Chile/RespuestaEnvioDTE_v10.xsd|`89d1102d2d78133af077651c574a4386299d2a3c3b406f8fe9f16884f27f4f68`|
|Chile/SiiTypes_v10.xsd|`ce9a84bde70aa9d0f9269d99acd3b0ea81d868022517ac31064b6cdfa0c45bdf`|
|Chile/xmldsignature_v10.xsd|`427e3225cd379ae92bae464b892dbf964665af92d453ac61774cffab38b95edb`|
|Paraguay/150/DE_Types_v150.xsd|`5eaa7045a478ae09ca5a97fcdc7641779614f812a284db875257334fbbfd17cd`|
|Paraguay/150/DE_v150.xsd|`83435e6aa50c36956e14ca3447a76c5eb551b26c75380b0314037f4b27561cb0`|
|Paraguay/150/Departamentos_v141.xsd|`1de13902a775dce85e124e814f1777dc24ab6f80903b23d3ffe05cdfce16351c`|
|Paraguay/150/Monedas_v150.xsd|`16520dd42b5a6e463cb9fb84c74b0a5c9c7ca8542c813636bb390accc7ccdd72`|
|Paraguay/150/Paises_v100.xsd|`b75edd6b8ee0a10115104b7f0a5f6963485e41d3b78bcb5ef715a0763ecdc592`|
|Paraguay/150/Unidades_Medida_v141.xsd|`8a25e5e5decc0540cfdf6adc9fa43a3599ff1e6e5ecbb33e24a202cdf872b9fd`|
|Paraguay/150/siRecepDE_v150.xsd|`c4f566981645ca42afa3c98cedb85be3da4d3520051ab9c253a0f9deae99372f`|
|Paraguay/150/xmldsig-core-schema.xsd|`f2c353a1238799c8cb2e996c9a4bb0ed9dba07a85e41c69f57e263d4b068dee6`|
|Uruguay/ACKCFE_DGI.xsd|`87a27da2cca8b83ac050f5384bc59bcfb2696ebdec38044089b44830fea83011`|
|Uruguay/ACKRepDiario.xsd|`184e9d3ed5f328b87cab984bcbd7399661991f6cb7ce00786a3daf0f4cfcc3c2`|
|Uruguay/ACKSobre.xsd|`d22a706e5492c567075617c8613c26576962d70d6f143e06692cbec753029ed5`|
|Uruguay/CFEDGI.xsd|`e08d9cd95f9128d065fdbfdcccd2d3eaef99604561c8711fdb5587362681af21`|
|Uruguay/CFEType.xsd|`81d718fa26bba9908d45cf05af47fa6d41bdedc0906f995628820f051f5f9ce5`|
|Uruguay/DGITypes.xsd|`5bbc462de995acc26c572e5392c5604539b76b6645e4677d06aba84347205769`|
|Uruguay/EnvioCFE.xsd|`38b411942eda7c229cf4048965654245ba6218f6079a00acfcbe1804e8daa58f`|
|Uruguay/ReporteDiarioCFE.xsd|`0c87a0d533025d48680da966bb007967c16ff44ab76ba65ac8089d7452fbb06b`|
|Uruguay/xenc-schema.xsd|`a7401e4126ea13975a444f418a173c1ed16785d85b70135728c39f2d74a3aaf9`|
|Uruguay/xmldsig-core-schema.xsd|`35cf8197da812c85e40d57891b35c94187569ed474a2dac813ce5090dafcd35c`|

|Página temporal HTTP 200|SHA-256 HTML sin garantía de estabilidad|
|---|---|
|[GitHub · 62](https://github.com/olagopirez/factible/tree/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec)|`ac91a5df6bd3694bf40b1372caaa06e7f9df02cfb8b8e4db565afd20e292a948`|
|[GitHub · 63](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/Formato_CFE_v25-2.pdf)|`ee7537b2ee52e04ed404cabd2eff2acb300e3d103ae0d9e8bfbaddc603cb053f`|
|[GitHub · 64](https://github.com/olagopirez/factible/tree/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/xsd)|`38b201faa9cff54ba959f013bad74028508c48651f76070da85bbca2cf9babed`|
|[GitHub · 65](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/ws-externos-recepcion.pdf)|`d21c7260f85638c16b715ab3c4a74fccb63b4c172b834ebbf63d75798356ae2d`|
|[GitHub · 66](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/ws-externos-consultas.pdf)|`f63ee328dcb30514bb01d17beb22618c262db375d0ded343ca40c043f3a7dc63`|
|[GitHub · 67](https://github.com/MathiasGonzalez/UruFactura/blob/acd87ff41e9ac75c238d2ae8d941185082438d71/src/UruFactura/Rut.cs)|`90fb74879bcc30c215cfd4d1b0923da79f44d8d0eeaf32bcab78309d1d7b1360`|
|[GitHub · 68](https://github.com/MathiasGonzalez/dgi-simulador/tree/64ec548753425ad581ad30a83369515a3fff21ee/src/DgiSimulador/Esquemas)|`8dce52d911ac71e0edb81fce701683ac32d1d6fa381e6dde34d18bbcb43ed89d`|
