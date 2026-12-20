# Matriz local de Chile

Cada fila cuenta como un control o grupo funcional delimitado. Completa significa completa dentro del alcance local descrito. Parcial deja supuestos o variantes sin cubrir. Orientativa requiere criterio del operador. Pendiente identifica un alcance no implementado. La matriz no mide el universo del SII. Ver [fuentes](official-sources.md), [fórmulas y excepciones](README.md) y [pruebas](../../Tests/ChileTests.cs). El guion indica ausencia de código oficial atribuido.

| Control | Código | Fuente | Componente | Alcance | Prueba | Estado |
|---|---|---|---|---|---|---|
| Consulta textual y separación por servicio | 0, RSC y otros | Catálogo | SiiCatalog | Consultas | Catalog, Origins | Completa |
| Cuerpo, DV y K | — | X, D | SiiXml | RUT local | Rut | Completa |
| Formato y longitud del folio | — | X | SiiXml | DTE | Change | Completa |
| Duplicados en archivo por clave | — | D | Chile | DTE | Multiple | Completa |
| Separación de importes por documento | — | D | Chile | Lote | Multiple | Completa |
| Recuento por tipo y emisor declarado | — | X | Chile | SetDTE | Change | Completa |
| Fecha de emisión existente | — | D | SiiValidator | DTE | Diagnostic | Completa |
| Rango D y H y pertenencia | — | T | SiiValidator | CAF | Diagnostic, Change | Completa |
| Emisor y tipo de autorización | — | T | SiiValidator | CAF | Diagnostic | Completa |
| Correspondencia de RE, TD, F, FE y RR | — | T | SiiValidator | TED | Change | Completa |
| Secuencia de ítems | — | D | SiiValidator | Detalle | Change | Completa |
| MontoItem simple con montos explícitos | — | D | SiiAmounts | CLP | Amounts, Change | Completa |
| IVA según base y tasa declaradas | — | D | SiiAmounts | Neto simple | Diagnostic | Completa |
| Total exento sin adicionales | — | D, B | SiiAmounts | 34, 41 | Amounts | Completa |
| Total neto más IVA y exento simple | — | D | SiiAmounts | 33 | Mixed, Diagnostic | Completa |
| Retención total única | 15 | D | SiiAmounts | 46 | Amounts, Change | Completa |
| Enumeraciones de impuesto y moneda del XSD | — | X | SiiSecurity | DTE v10 | Diagnostic, Amounts | Completa |
| Motivo de traslado 1 a 9 | — | X | SiiValidator | 52 | Change | Completa |
| Presencia de referencia de nota | — | D | SiiValidator | 56, 61, 111, 112 | Reference | Completa |
| CodRef y texto con monto cero | 1, 2, 3 | D | SiiValidator | Notas | Amounts, Change | Completa |
| Unicidad de referencia de firma local | — | T | SiiSecurity | DTE | Signature | Completa |
| Esquemas por raíz local y dependencias | — | X | SiiSecurity | 7 raíces | Schema, Responses | Completa |
| Enmascarado de RSASK y contraseña etiquetada | — | Seguridad local | SafeXml | XML | Secret | Completa |
| Lectura de estadísticas declaradas | — | X | SiiResponses | RESULTADO_ENVIO | Responses | Completa |
| Recepción frente a respuesta comercial | 0, 1, 2 | formato_ic | SiiResponses | Intercambio | Service | Completa |
| Perfil fiscal, giro, actividad, receptor y boletas | — | D, B | SiiValidator | DTE | Ticket, Change | Parcial |
| Correspondencia y truncamiento de TED | — | T | SiiValidator | TED | Change | Parcial |
| FRMT con RSA y DD literal | — | T | SiiSecurity | TED | Ted | Parcial |
| XMLDSig y vigencia a hora local | — | T | SiiSecurity | DTE y conjunto | Signature | Parcial |
| Formas de pago, fechas y cuotas | — | D | SiiValidator | IdDoc | Payment | Parcial |
| Líneas brutas, mixtas y ajustes globales | — | D, B | SiiAmounts | Factura y boleta | Mixed, Gross, Global | Parcial |
| Códigos con suma o retención e IVANoRet | 15, 24, 30 y otros | D | SiiAmounts | Compra y factura | PartialRetention, Amounts | Parcial |
| Peso, flete, seguro y bultos | — | D | SiiAmounts | Exportación | Customs | Parcial |
| Referencias no fiscales, fecha, tipo y relación | — | D | SiiValidator | Referencia | Reference, Change | Parcial |
| Respuestas, acuses y SOAP con contexto | EPR, DOK, RSC | Catálogo, X | SiiResponses | Envío y consulta | Responses, Service | Parcial |
| Comparación por identidad, referencia y resultado | — | D, X | SiiComparator | Pares y lotes | Pairs, Ambiguous | Parcial |
| Diferencias pequeñas y redondeos | — | Criterio local | SiiAmounts | Importes | Rounding | Orientativa |
| Tasa general de IVA según fecha | — | V | SiiAmounts | Nacional | History, Change | Orientativa |
| Conversión extranjera a CLP | — | D | SiiAmounts | Exportación | Change | Orientativa |
| Impuestos específicos y componentes | 28, 35, 51, 52 | J | SiiSpecialTax | Combustibles | Special | Orientativa |
| Autorización real, vigencia por régimen y FRMA con clave oficial | — | T | — | CAF | — | Pendiente |
| Padrón, revocación, confianza y titularidad | — | T | — | Externo | — | Pendiente |
| Tasas históricas especiales, créditos, comisiones y liquidación completa | — | D | — | Regímenes especiales | — | Pendiente |
| Catálogos aduaneros vigentes, cotización externa y conversión por producto | — | D | — | Exportación | — | Pendiente |
| Contrato XML y tasas de honorarios | — | H | — | Honorarios | — | Pendiente |
| SubTotInfo fiscal, importes acumulados de notas e historial de pagos | — | D | — | Historial y subtotales | — | Pendiente |
