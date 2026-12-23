# Argentina · Translog y WSFEv1 · Fase 7A

[MAP-001](../../audit/improvement-backlog.md#map-001--falta-evidencia-para-unir-xml-con-pantallas-y-registros) sigue abierto. Este avance parcial permite localizar datos que conviene revisar antes de transmitir. La fuente es el relevamiento funcional de una configuración. Se cotejaron registros y XML sin inspeccionar el generador ni verificar independientemente autorizaciones ante ARCA. Desde 6E, Vite extrae únicamente las referencias catalog_verified de WSFEv1 para orientar la corrección por ruta y tipo. Cliente.VAT_ID identifica un dato lógico. La pantalla sigue sin confirmar. Se mantienen los [controles de 6C](../../remediation/phase-6c/README.md) y las [fuentes fiscales](../../argentina/official-sources.md).

## Cómo consultar el diccionario

En [field-mapping.json](field-mapping.json), buscar por país, servicio, tipo ARCA y ruta de texto desde FECAESolicitar. Las rutas usan nombres locales sin prefijos ni índices. Para rastrear un dato de Translog, buscar por entidad lógica y campo, incluidos los alternativos, y comprobar las condiciones de cada entrada. Las entidades no designan tablas físicas. Un valor nulo indica que ese dato se desconoce o no corresponde según el estado. La versión 1 conserva identificadores independientes del orden. Mantenerlos al revisar una entrada y versionar los cambios con su evidencia.

| Estado | Alcance |
|---|---|
| observed_match | Coincidencia funcional o vínculo observado en la muestra |
| catalog_verified | Traducción respaldada por el maestro local |
| inferred | Recorrido candidato que explica los registros |
| pending | Origen pendiente |
| not_applicable | Identificador interno sin destino XML directo |

Los tipos delimitan el alcance de consulta. Las condiciones y los ejemplos acotan la evidencia. Cada referencia en cases apunta a una clave de [synthetic-cases.json](synthetic-cases.json). Un ejemplo da contexto incluso cuando el campo pendiente está ausente. Los fragmentos omiten datos ajenos al caso y usan EMISOR y RECEPTOR como símbolos sin valor fiscal. No son solicitudes transmisibles.

| Caso | Código local y tipo ARCA | Qué revisar |
|---|---|---|
| fa | FAE · Factura A (1) | USD a ARS y cotizaciones almacenadas diferentes |
| nc | NCAE · Nota de crédito A (3) | USD a ARS, número alternativo, aplicación a fa y subtotales inconsistentes |
| fb | FCB · Factura B (6) | Cliente extranjero exento |
| nd | NDC · Nota de débito A (2) | Diferencia de cambio, asociación directa y pago anterior al vencimiento |
| lote | NDC · tres notas de débito A (2) | Tres detalles en distinto orden que los registros |

Estos códigos internos pueden variar entre instalaciones. En cada envío contar FECAEDetRequest para CantReg. Identificar por emisor cuando se conozca, tipo, punto de venta y numeración desde/hasta. El índice solo ubica el detalle. Si faltan claves o hay varios candidatos, conservar la incertidumbre.

## Receptor y origen de los importes

Para investigar CondicionIVAReceptorId, seguir Cabecera.Client_ID hasta Cliente.Record_ID_Clients, distinto de Cliente.ID. Buscar Cliente.VAT_ID en MaestroIVA.ID y leer AFIP_CODE. En fb, E conduce a 4. Los once códigos conocidos de vatCodes y los cuatro vacíos describen ese maestro. Un vacío no demuestra rechazo. Consultar por separado el [catálogo fiscal y la compatibilidad por tipo](../../../backend/Catalogs/Argentina/vat-conditions.json). Country_ID por sí solo no determina el tipo ni el IVA.

ClientCUIT, ClientCondIVA, ClientRazonS y VAT_Condition de cabecera pueden faltar con XML completo. Active, Enterprise_ID, Plan_Account_ID_In o Condicion_IVA vacíos o desactivados tampoco justifican por sí solos un error.

Seleccionar la familia por la moneda transmitida y la configuración de Contabilidad. En fa, aunque Currency_ID indica USD, el XML contiene PES y MonCotiz igual a 1. Revisar Imp_Total_MonLeg y los campos legales indicados, con sufijo habitual _Leg. Registrar ambigüedad si no puede distinguirse esta familia de la original sin sufijo o la principal _Pri. Priorizar los importes almacenados. Evitar recalcular con Pri_Exchange o Sec_Exchange aunque difieran. Ex_MonCurLeg no determina MonCotiz ni BI determina ImpNeto. Usar decimal, conservar precisión intermedia y contemplar el redondeo final sin presuponer un método para los empates.

Los vínculos de ítems y itemFields contextualizan agregados. Quantity admite decimales. Imp_Total excluye IVA y TotalMasIVA lo incluye en la muestra. Revisar Gravado e IVA en cada línea, incluso si se repiten Service_ID o Charge_ID. Tipo_IVA y Porc_IVA_1/2/3 aislados son insuficientes. Subtotal_Gravado y Subtotal_NoGravado pueden discrepar, especialmente en NC y ND. Price_Leg, Price_Pri, Price_Ex, TotalMasIVA_EX e Imp_IVA_Ex pudieron quedar en cero. Conservar el signo de las NC. WSFEv1 no transmite estos servicios individualmente.

## Asociaciones y fechas

En nc, con FEAR_ASOC_* vacíos, la aplicación apunta a fa por CodNum. La ruta es inferida. En nd los campos directos explican la asociación sin aplicación contable. Revisar todas las asociaciones, distinguir anulados y registrar coincidencias ambiguas. Reference y Observations no identifican de forma definitiva. El CUIT asociado coincidió con el emisor en nc y con el receptor en nd. Ninguna observación modifica los controles fiscales.

En nd se observó EsDifCambio verdadero y ND_DifExchange falso, moneda original ARG y principal USD. Multiplicar los importes originales de la factura A por la diferencia de cotizaciones permitió reconstruir el importe. Es una observación complementaria sin exigencia XML adicional.

Concepto fue 2 con Presta Servicios en falso. Las dos fechas de servicio y el vencimiento coincidieron con la emisión, aunque Fecha_Pago era anterior en la ND. Evitar conversiones directas a partir de esos indicadores. Ver [pendientes](pending-mappings.md).
