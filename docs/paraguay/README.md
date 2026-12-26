# Paraguay · SIFEN / e-Kuatia

El análisis sirve para investigar un rechazo antes de corregir el sistema emisor. Una comprobación local no demuestra que DNIT haya recibido, aprobado o registrado un documento. Los estados y mensajes proceden exclusivamente del archivo proporcionado.

## Probar en local

Seguir los [pasos de ejecución](../../README.md#ejecución-local) con .NET 10 LTS y Node. En el analizador se puede buscar sin adjuntar archivos. En el comparador, elegir dos XML en cualquier orden. Abrir **Comparación fiscal** para los datos y **Comparación estructural** para revisar prefijos normalizados, contenedores y metadatos. En el informe se puede filtrar por categoría, gravedad, comprobante, código, ítem o CDC. El CSV y el resumen reúnen el informe completo aunque haya filtros.

Con los dos servidores activos, `npm run smoke` en frontend prueba Chromium. Desde la raíz, `dotnet test --filter FullyQualifiedName~ParaguayTests` ejecuta los casos del país. Mantener los ejemplos junto al proyecto de pruebas. La verificación de firma genera un certificado de prueba en memoria y modifica el contenido para comprobar el rechazo.

## Alcance y versiones

Se localiza cada DE por nombre local dentro de rDE, sobres SOAP y contenedores sin mezclar comprobantes. Solo se aplican las reglas de la versión 150 si hay un dVerFor inequívoco. Para fragmentos sin versión se conserva la suma orientativa previa cuando existe el grupo completo. El detalle de identificación se basa en el XSD de la [copia instalada](../../backend/Schemas/Paraguay/150). Se reconocen factura 1, autofactura 4, notas de crédito 5 y débito 6, remisión 7 y boletas 9 y 10. Las boletas se limitan a identificación, estructura y cabecera. Exportación 2, importación 3 y retención 8 están comentadas en el tipo de descripción del esquema instalado y se dejan sin confirmar. El esquema incluye dSisFact aunque la NT 10 lo elimina. Se informa el resultado del esquema sin inferir vigencia normativa.

El endpoint de Swagger `GET /api/sifen/errors?q=2441` responde con código de cuatro posiciones, operación, nivel de soporte, categoría, campos, texto del documento oficial, página PDF y fuente. Las palabras se combinan, sin distinguir mayúsculas ni acentos. Los números buscan prefijos de código. `entry.description` contiene la transcripción documental, `guide` y las categorías son editoriales. El catálogo incluye resultados positivos, eventos y exclusiones históricas. Consultar [fuentes](official-sources.md) y [matriz](coverage.md).

El mensaje del servicio prevalece como evidencia. Con códigos de varias ediciones se ofrece la revisión de referencia más reciente del catálogo, sin reconstruir toda la legislación histórica. Ante 0421 se conservan tanto la tabla G del manual como BL02, que discrepan. También se conservan los contextos de 2416 y 2419 sin elegir automáticamente. 0300 indica recepción de lote, 0361 procesamiento y 0362 conclusión. Revisar cada gResProcLote y sus gResProc. 0260 corresponde a autorización informada y 0600 a registro de evento. Un identificador de evento no se usa como CDC.

## Cálculos reproducibles

- El CDC de 44 posiciones concatena iTiDE (2), dRucEm (8), dDVEmi (1), dEst (3), dPunExp (3), dNumDoc (7), iTipCont (1), dFeEmiDE en AAAAMMDD (8), iTipEmi (1), dCodSeg (9) y dDVId (1). Se completan a la izquierda el tipo y RUC. Se admite A–D al final del RUC según tCDC. Para el DV se sustituyen las letras por su código decimal y se multiplican los dígitos de derecha a izquierda por 2 a 11, cíclicamente. Con resto de la suma módulo 11 igual a 0 o 1 el DV es 0. En los demás casos es 11 menos el resto. El dCodSeg incorporado al CDC no es el secreto CSC.
- Para contribuyentes se comprueban RUC y DV separados. Para no contribuyentes se controla la identificación con excepción B2F. El receptor innominado se expresa con tipo 5, número 0 y Sin Nombre. Desde 27/09/2024 se comprueban las restricciones de la NT 23. Desde 01/01/2025, NT 24 y art. 6 del Decreto 872/2023, se verifica el umbral de Gs. 7.000.000 cuando hay tipo de transacción, con excepción de muestras médicas. Se usa dTotalGs en moneda extranjera.
- El bruto del ítem es precio por cantidad. El neto ordinario es (precio menos descuentos particular y global menos anticipos particular y global) por cantidad. En autofactura se usa precio por cantidad. Los cuatro ajustes se acumulan por cantidad conforme a NT 1. Los porcentajes EA003 y EA004 se contrastan con el precio, con variación de 0,8 puntos según las validaciones 1861 y 1862.
- Desde 17/06/2023, conforme a NT 13, con N igual a dTotOpeItem, P igual a dPropIVA y T igual a dTasaIVA, la base gravada para afectaciones 1 y 4 es `100 × N × P / (10000 + T × P)`. Para 4 la exenta es `100 × N × (100 − P) / (10000 + T × P)`. Para 1 la base exenta es cero. Exonerado 2 y exento 3 llevan ambas bases y liquidación en cero. La liquidación gravada es la base declarada por T dividido 100. Se exige P de 100 para gravado, entre 0 y 100 sin extremos para parcial y 0 para 2 y 3. La tasa es 5 o 10 para gravado o parcial y 0 para 2 y 3.
- dSubExe reúne netos exentos y bases exentas parciales. dSubExo acumula exonerados. dSub5 y dSub10 suman netos gravados y, para parciales, base gravada más IVA. dTotOpe suma los cuatro subtotales. dTotGralOpe es dTotOpe menos dRedon más dComi. dTotIVA suma dIVA5 y dIVA10, resta dLiqTotIVA5 y dLiqTotIVA10 y agrega dIVAComi. La base total es dBaseGrav5 más dBaseGrav10. Para cambio global, dTotalGs es el total general por dTiCam. Por ítem se acumulan dTotOpeGs y se compara cada conversión con neto por dTiCamIt.
- Se usa decimal y se compara el resultado redondeado a ocho decimales con mitades alejadas de cero. La comparación de enteros en PYG es exacta. El grupo F del MT admite 0,50 de variación en moneda extranjera o cálculos con decimales. Se revisa la reducción al múltiplo inferior de 50 cuando se declara redondeo en PYG entero, según los ejemplos del MT y Resolución SEDECO 347/2014. No se determina el reparto de un redondeo mixto. Una suma sobre un grupo de ítems vacío aporta cero. Si falta un operando de la fórmula, incluso un ajuste opcional, se omite esa comprobación. Un cero informado sí se procesa. Las diferencias en cuotas, vuelto, pagos y cronología sin regla concluyente se señalan para revisión.

## Asociación y comparación

Se distinguen datos electrónicos H002=1, impresos 2 y constancia electrónica 3. Una factura solo se cruza con una nota usando su CDC único en dCdCDERef. La orientación de las columnas sigue el orden de carga. Se leen todas las referencias aunque el MT contemple una sola para notas en 2415. La comparación revisa RUC de emisor y fusión, identificación de receptor y moneda. El 2441 se señala al comparar identificaciones equivalentes diferentes en la referencia, sin certificar la ausencia de nominaciones. Los artículos se cruzan por dCodInt único. Una diferencia de cantidades o importes puede corresponder a un ajuste parcial. Las claves repetidas quedan para revisión. El control 2417 compara solo una nota contra la factura disponible y no deduce saldo histórico.

Los resultados se vinculan a un envío por CDC válido y único. Se muestran el código, los campos disponibles y la guía, hasta 25 coincidencias de detalle. Si faltan claves o resultan ambiguas, el diagnóstico permanece en la respuesta. Cambiar solamente la envoltura no representa por sí solo una discrepancia fiscal.

## Firma, estructura y privacidad

Los XSD se compilan en memoria desde el directorio fijo con dependencias locales y resolutor externo nulo. Se valida el rDE original, se conservan hasta 30 incidencias de esquema y se dan ruta, línea y posición, sin copiar el texto de excepción que podría incluir valores sensibles. Cuando la restricción exacta no puede aislarse se indica tipo, orden o cardinalidad. No se descarga la ubicación sugerida por el XML. Los servicios de respuesta, solicitudes de evento y otras versiones no reciben validación XSD integral.

Antes de ocultar credenciales se relee el original conservando espacios. SignedXml de .NET comprueba una referencia local única al DE, C14N, RSA-SHA256, transformaciones enveloped y C14N exclusiva, digest SHA-256 y certificado público DER. Se compara la vigencia a dFecFirma en America/Asuncion. La integridad con una clave incluida no prueba titularidad, confianza ni ausencia de revocación. No se accede a URLs del XML. Para el QR se comparan host, ruta, versión, CDC, fecha y digest hexadecimales, identificación, totales, cantidad y formatos de IdCSC y cHashQR. Nunca se requiere CSC. El hash QR no se recalcula.

Los límites generales están en el README. Además se rechazan contenedores anidados, más de 100 DE o rDE, más de 1000 nodos de resultado o estado, datos escalares de DE mayores de 4096 caracteres y mensajes de respuesta mayores de 2048. No se persisten archivos. La vista, el CSV y el portapapeles contienen datos fiscales, aunque se oculten firma, certificado, QR y credenciales reconocidas. Revisar antes de compartir.

## Ejemplos

Todos están en [frontend/public/examples](../../frontend/public/examples) con prefijo `py-` y extensión `.xml`. Los DE sin firma generan un aviso de integridad no verificada y error XSD por Signature ausente. Ninguno representa una autorización real.

| Archivo | Resultado esperado |
| --- | --- |
| factura | CDC y dos RUC coherentes, base 200, IVA 20 y total 220 |
| cdc | Falla DV 1003 |
| ruc | DV de emisor incorrecto, 1253 |
| iva | Base y liquidación incorrectas, 1911 y 1913 |
| totales | Suma incorrecta, 2362 |
| usd | Cambio global de 7000 y equivalente de 1540000 |
| timbrado | Emisión anterior al inicio, 1103 |
| credito | Nota total vinculada a factura |
| parcial | Nota por 110 frente a 220, diferencia esperable |
| referencia | Apunta a otra nota, revisar 2414 |
| debito | Nota de débito vinculada |
| receptor | Comparar con factura para ver la incompatibilidad 2441 |
| rechazo | Respuesta simulada 2441, comparar con credito |
| desconocido | Se conservan 9999 y su mensaje |
| registrado | Comparar con factura, cambio de descripción y contenedor adicional |
| lote | 0362 con una aprobación y un rechazo ficticios |
| xsd | Falta dEst |
| firma | Referencia de firma inválida y QR de dominio incompatible |
| multiple | Errores simultáneos en numeración, moneda e IVA |

## Revisión 6B

D221 informado requiere D222 en NT 28. El chequeo de presencia no acredita correspondencia territorial. Para 1321 importa dFecProc del protocolo, no la fecha de emisión. Ver [fechas y fuentes](../remediation/phase-6b/source-verification.md).
