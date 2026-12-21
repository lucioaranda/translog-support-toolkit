# Matriz de cobertura local

F representa el Formato CFE 25-2, X el paquete 1.44.2 y WS el documento de recepción. Ver [fuentes](official-sources.md). Los códigos indican conceptos relacionados del catálogo. Ningún control local los emite como rechazo de DGI. Las pruebas mencionadas están en UruguayTests o en smoke.mjs.

| Grupo | Código | Fuente | Componente y alcance | Tipo | Prueba | Estado |
|---|---|---|---|---|---|---|
| Denominación | 42 valores | F tabla A | DgiCatalog, lectura de tipo declarado | CFE y CFC | Catalog, Local | Completa dentro del alcance local |
| Buscador | 93 identificadores | Mensajes v19 y X DGITypes | DgiCatalog, código y contexto | Acuses | Catalog, smoke | Parcial |
| RUT | — | X RUCType, F A40 | DgiValidator, longitud y caracteres | Emisor y receptor tipo 2 | Foreign, Finding | Completa dentro del alcance local |
| Dígito | — | Fuente secundaria | DgiValidator, módulo 11 sin padrón | RUT | Foreign | Orientativa |
| CAE y número | E03, E09 | F G, X CAEDataType | DgiValidator, rango y vencimiento declarado | CFE | Finding | Parcial |
| Identificación, fecha y pago | — | F A1–13 | DgiValidator, fechas civiles, pago y receptor | Según familia | Finding, Local | Parcial |
| Moneda y cambio | E10 | F A110–111 | DgiValidator, código y factor positivo | Con importes | Local, Finding | Parcial |
| Ítems | — | F A126 y B24 | DgiValidator, conteo, línea y ajustes | Detalle simple | Finding | Parcial |
| IVA y suma | — | F A112–124, tabla B | DgiValidator y DgiBases, tasas básica y mínima, detalle y ajustes | Totales | Local, Finding | Parcial |
| Retenciones y pago | — | F A125–130, B21–23 | DgiValidator, sumas y agrupación de créditos | RetencPercep | Retention, Finding | Parcial |
| Exportación y contingencia | C03–C15 según contexto | F tabla A y A13 | Identificación, cláusula y observaciones | eFact_Exp y CFC | Finding, Local | Parcial |
| Referencias | E12 | F F, X Referencia | Individual, global, repetición y autorreferencia | Notas | Link, NoLink | Parcial |
| Sobre y SOAP | S01–S08, S20 | X EnvioCFE, WS | Uruguay y SafeXml, cantidad, emisor y duplicados | EnvioCFE | Context, SoapXmlData | Parcial |
| Acuses | AE, BE, CE, FE, AS, BS, AR, BR, BA | X ACK | Uruguay, estado, motivo y glosa por detalle | ACKCFE, ACKSobre, ACKRepDiario | Context, SignedReport | Parcial |
| Reporte | R01–R06 v19, R07 solo anotación | X ReporteDiarioCFE | Uruguay, conteos y rangos invertidos | Reporte | Finding | Parcial |
| Comparación | — | F A y F | DgiComparator, clave y referencias en ambos órdenes | CFE, sobre y ACKCFE | Link, NoLink, SameNumberDifferentIssuer | Parcial |
| Estructura | — | X | DgiSecurity, namespace DGI y seis raíces | CFE, EnvioCFE, Reporte y tres ACK | SignedReport, Redaction | Parcial |
| Firma | E04, R03 | F I, X XMLDSig | DgiSecurity, integridad y ventana temporal del certificado | Raíz compatible | SignedReport | Parcial |
| QR | — | F sello digital | DgiSecurity, identidad e importe en enlace textual | CFE | PrintedQr | Parcial |
| DTD, ocultamiento y CSV | — | AGENTS.md | SafeXml, API y csv | Todos | Redaction, SoapXmlData, smoke | Parcial |
| Padrón, titularidad, revocación, CAE externo y autorización | — | Requieren evidencia adicional | Sin consulta remota | Todos | Sin ejecutar | Pendiente |

## Límites operativos

Los XSD se compilan en memoria. No se sigue schemaLocation del documento. Solo se ignora la declaración DTD de dependencias locales de confianza. El XML externo, incluido xmlData, prohíbe DTD. Se comunican hasta ocho errores de esquema por carga útil sin reproducir mensajes del parser que puedan contener secretos. Para acuses entre empresas se necesita otro perfil. Los documentos sin namespace se analizan como fragmentos.

La firma se comprueba en el original antes de ocultar contenido. Se admite una firma XMLDSig de raíz con referencia vacía, transformación enveloped, certificado X.509 incorporado y algoritmos compatibles con SignedXml. No se valida la confianza, titularidad, habilitación ni revocación. CFEType describe el uso de X509IssuerSerial con certificado del sobre. Ese vínculo, firmas anidadas, adenda, fecha de firma frente a vigencia y firmas múltiples quedan sin verificar. El QR se lee solo si aparece su URL textual en un nodo. No se abre, no se procesa una imagen ni se verifica fecha o hash.

Faltan la reconstrucción de bases por indicador, descuentos globales, regímenes especiales, topes por UI, monedas históricas, padrón de retenciones, reglas exhaustivas de e-Resguardo, exportación y contingencia, compatibilidad normativa de notas múltiples, conciliación diaria entre archivos y acuses de servicios de consulta. Los ejemplos simplificados no certifican conformidad fiscal ni aceptación.
