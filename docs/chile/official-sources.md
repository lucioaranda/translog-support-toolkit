# Fuentes oficiales y trazabilidad

Las fechas indicadas son las de los documentos. Salvo mención explícita, la fecha legal de aplicación histórica queda por corroborar. El perfil se compara con la copia local. Para documentos antiguos, comprobar la versión de origen antes de concluir que hay un error. Las recomendaciones y la gravedad son editoriales.

| Clave | Documento, edición y sección | Aplicación |
|---|---|---|
| D | [Formato DTE](https://www.sii.cl/factura_electronica/factura_mercado/formato_dte.pdf) 2.2, 10/07/2019, pp. 10–30, 31–42 y tabla final | Identificación, cabecera, partes, exportación, importes, detalle, ajustes, referencia, impuestos y retenciones |
| B | [Formato boletas de ventas y servicios](https://www.sii.cl/factura_electronica/factura_mercado/formato_boleta_electronica.pdf) 4.2, 08/09/2025, campos 4–6, 11–18 y 32–36 | Servicio, receptor, líneas netas o brutas, exención. El código interno con RUT 0 puede discrepar del patrón RUT del esquema |
| T | [Instructivo emisión DTE](https://www.sii.cl/factura_electronica/factura_mercado/instructivo_emision.pdf) 28/10/2021, anexos, pp. 10–20 y 26 | Autorización de folios, timbre, caracteres y firma |
| V | [Circular 47 de 2003](https://www.sii.cl/documentos/circulares/2003/circu47.htm), aumento del IVA | Referencia al cambio del 01/10/2003. Pendiente consolidar modificaciones y excepciones por período |
| J | [Instructivo sobre validaciones DTE](https://www.sii.cl/servicios_online/docs/instructivo_sobre_validaciones_dte.pdf) junio de 2026, pp. 3–6 | Cambios de impuestos específicos sujetos a calendario de certificación y producción. La estructura nueva puede diferir del XSD descargado |
| H | [Ayuda de boletas de honorarios](https://www.sii.cl/boleta_honorarios/ayuda.htm) | Sin contrato XML verificable para el flujo de Translog en las fuentes revisadas |
| X | [Índice de esquemas XML del SII](https://www.sii.cl/servicios_online/3532-formato_xml-3811.html) | Enumeraciones ImpAdicDTEType y TipMonType, RUTType, FolioType, orden, obligatoriedad y límites por raíz |

## Catálogo local, revisión 1

El [JSON](../../backend/Catalogs/Chile/sii-errors.json) registra 95 entradas, 59 cadenas de código distintas. Cada entrada lleva su página de PDF y clave de fuente. La API completa el enlace, versión, posible causa y recomendación. No es un inventario exhaustivo de rechazos de producción ni una lista de reglas implementadas. Un código sin contexto unívoco conserva el mensaje sin asignarle una definición arbitraria.

| Fuente | Edición y sección | Entradas |
|---|---|---|
| [envio](https://www.sii.cl/factura_electronica/factura_mercado/envio.pdf) | Envío automático 1.5, 31/10/2003, §§2.1–2.2. Tabla histórica de STATUS. Para 5 se conserva la tabla y se debe revisar el mensaje del ejemplo divergente | 9 |
| [estado_envio](https://www.sii.cl/factura_electronica/factura_mercado/estado_envio.pdf) | Consulta de estado de upload 1.10, 08/11/2004, §§3–4. Se preservan SDK y PRD de ejemplos separados de SOK y PDR de la tabla | 35 |
| [estado_dte](https://www.sii.cl/factura_electronica/factura_mercado/estado_dte.pdf) | Consulta de estado DTE 1.10, 22/12/2010, §§3–4. ERR_CODE, SQL_CODE y SRV_CODE tienen contexto independiente | 35 |
| [formato_ic](https://www.sii.cl/factura_electronica/factura_mercado/formato_ic.pdf) | Formato mensaje de respuesta a DTE 1.0, 13/04/2005, pp. 7–9. Recepción de envío, recepción de DTE y resultado comercial | 16 |

## Esquemas locales

Los nombres v10 y v11 identifican archivos del proveedor. EnvioBOLETA_v11 exige atributo version 1.0. RESULTADO_ENVIO carece de namespace y los restantes perfiles tributarios usan http://www.sii.cl/SiiDte. Los recibos conservan su propia dependencia SiiTypes. No se resolvieron recursos del XML de entrada. Se muestran hasta 50 incidencias de esquema con contexto y restricción cuando el motor la identifica, omitiendo el texto bruto de excepciones para evitar exponer secretos. El ZIP de intercambio usa las dependencias compartidas de DTE.

| Ruta desde backend/Schemas/Chile | ZIP oficial | SHA-256 |
|---|---|---|
| DTE_v10.xsd | [schema_dte.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_dte.zip) | `85518401b7dddac1bc0b7b99646a1ce353a4afa645344ea5f10af3a2e6676b37` |
| EnvioBOLETA_v11.xsd | [schema_envio_bol.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_envio_bol.zip) | `e0fbbaf70b0ac8ea2c0ac2310edac41bdd3773cef20fccf6d97e5b92ebeedaa9` |
| EnvioDTE_v10.xsd | [schema_dte.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_dte.zip) | `33ea8dd38c895c359dddbcd21feb5acf8a4717f7f67524a6b0dd9a83d76920eb` |
| EnvioRecibos_v10.xsd | [schema19983.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema19983.zip) | `876865a1eb60def5c0109f9568ef4b6dca9301143efcbc727ab4ccc001f604e3` |
| Recibos/SiiTypes_v10.xsd | [schema19983.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema19983.zip) | `fb1e48eaff85b6f561348f363c6828cc62867b4dceb5d44c6f852a0c0f53b598` |
| Recibos_v10.xsd | [schema19983.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema19983.zip) | `20eaf6f76fa966b90bf2a7bd17f8b373a7fcb6c60f97aae11377cb2999c57605` |
| RespSII_v10.xsd | [schema_resp.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_resp.zip) | `4c64489e615bc5def37f00c3f1b10f7c532fddd4c551a5f20118f7b6a03068a3` |
| RespuestaEnvioDTE_v10.xsd | [schema_ic.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_ic.zip) | `89d1102d2d78133af077651c574a4386299d2a3c3b406f8fe9f16884f27f4f68` |
| SiiTypes_v10.xsd | [schema_dte.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_dte.zip) | `ce9a84bde70aa9d0f9269d99acd3b0ea81d868022517ac31064b6cdfa0c45bdf` |
| xmldsignature_v10.xsd | [schema_dte.zip](https://www.sii.cl/factura_electronica/factura_mercado/schema_dte.zip) | `427e3225cd379ae92bae464b892dbf964665af92d453ac61774cffab38b95edb` |
