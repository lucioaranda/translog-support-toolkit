# Matriz de capacidades

C significa completo dentro del alcance indicado en la fila. P indica parcial, O orientativo, T pendiente, NA no aplicable al formato evaluado y NV no verificable con la evidencia disponible. Las celdas identifican el dato, control o ausencia que justifica la clasificación. Se usan como referencia Argentina.Inspect y Validators/Argentina, SifenValidator y sus parciales, SiiValidator y sus parciales y DgiValidator.Analyze con Uruguay.Inspect. Para respuestas, firmas y comparación, ver [trazabilidad fiscal](fiscal-audit.md), [seguridad](security-audit.md) y [comparadores](technical-audit.md).

|Capacidad|AR · WSFEv1|PY · SIFEN 150|CL · DTE|UY · CFE|
|---|---|---|---|---|
|Detección|P Obs genérico|P marcadores DE|P nombres locales|P Payloads con URI o vacío|
|Tipos|P 36 claves|P 7 tipos, dos limitados|P 12, no honorarios|P 42 CFE/CFC|
|Catálogo|P 496, ámbito 700|P 509, historia por orden|P 59, consulta contextual|P 93, conflicto v19|
|Buscar código local por GET|C 10243|C 2441|C RSC|C E04|
|ID tributaria|P CUIT asociado|P DV RUC|P módulo 11 con K|O RUT secundario|
|Emisor|P Auth y cabecera|P RUC y actividad|P giro y Acteco|P RUC y razón|
|Receptor|P condición IVA|P distrito NT28|P RUT y boleta|P país y tipo|
|Numeración|P desde y hasta|P CDC y establecimiento|P folio y CAF|P serie y rango|
|Autorización informada|P CAE, CAEA|P protocolo y 0260|P estado y folio|P CAE declarado|
|Vigencia real externa|NV padrón|NV timbrado|NV CAF auténtico|NV CAE activo|
|Fechas|P AAAAMMDD|P emisión y firma|P referencias y TED|P vencimiento y CAE|
|Moneda|P extrae MonId|P lista XSD|P TipMonType|O tres letras|
|Cambio|T control PES 10039|P global e ítem|O conversión CLP|P positivo si extranjera|
|Productos|NA WSFE sin detalle|P cantidades y precios|P grupos repetidos|P línea y cantidad|
|IVA|P sumas de alícuotas|P 5, 10 y parcial|P 19 y exentos|P 22 y 10 sin conciliar base|
|Especiales|P suma tributos|P ISC sin fórmula integral|O componentes de combustible|P otra tasa declarada|
|Retenciones|NA sin grupo autónomo en este flujo|T sin perfil específico|P compra 46|O tasa declarada y 2181|
|Descuentos|NA sin líneas|P unitario y global|P línea y global|P por línea|
|Recargos|NA sin líneas|O comisión, sin generalizar|P DscRcgGlobal|P RecargoMnt|
|Totales|P omite 49|P grupo F|P excepciones 43/52|P A124 y A130|
|Referencias|P individual y período|P CDC o impreso|P CodRef|P individual y global|
|Nota de crédito|P MiPyME y ordinaria|P tipo 5 y saldo|P 61 y 112|P nota parcial por referencia|
|Nota de débito|P matriz por clase|P tipo 6|P 56 y 111|P familia de notas|
|Exportación|NA WSFEX separado|O receptor B2F|P 110–112 y aduana|P eFact_Exp y cláusula|
|Pago|T condiciones específicas FCE|P contado y crédito|O saldo y pagos|P FmaPago|
|Sobre|P búsqueda SOAP|P rDE|P SetDTE|P EnvioCFE y xmlData|
|Lote|P resultados por detalle|P estados por CDC|P conteo y carátula|P cantidad e identidad|
|Respuesta|P Err, Obs, Evt|P lote y documento|P técnica y comercial|P ACK y motivos|
|Eventos|P Evt como mensaje|P solicitud y 0600|NA sin evento SIFEN en DTE|NA acuses tratados aparte|
|Reporte diario|NA contrato WSFE|NA perfil DE|NA fuera del DTE evaluado|P C26 sin rangos completos|
|Contingencia|P mensajes CAEA|O iTipEmi|NV flujo no acreditado|P 2xx y ObsCFC|
|XSD local|T WSDL sin paquete|P 8 archivos|P 10 archivos|P 10 de copia|
|Integridad de firma|NA autenticación de servicio|P referencia DE|P DTE y envío|P solo raíz|
|QR|NA payload WSFE|P parámetros sin CSC|NA TED separado|O identidad e importe|
|Comparación|P filas mezcladas|P CDC y dCodInt|P clave y grupos|P clave y posición|
|Pruebas|P 61 de suite propia|P 144|P 100|P 47|
|Seguridad|P SafeXml y Auth|P SafeXml y QR|P SafeXml y CAF|P SafeXml y SOAP|
|Documentación|P expediente único|P guía y matriz|P guía y ejemplos|P guía anterior al cotejo|
|Fuentes|P manual y WSDL|P MT y NT|P DTE e índice|P formatos, ZIP pendiente|
|Mapeo Translog|T ruta sin equivalente|T CDC sin clave interna|T folio sin pantalla|T identidad sin esquema de datos|

Los 11 casos de XmlTests son transversales. NA se limita al contrato examinado. Una herramienta futura puede tener otro alcance. No se asigna porcentaje normativo.
