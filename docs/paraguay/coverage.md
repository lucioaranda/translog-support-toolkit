# Matriz de cobertura

Cada fila cuenta una regla o un grupo estrechamente relacionado dentro del alcance indicado. Los códigos identifican referencias documentales y no determinan el conteo. Una regla completa comprueba el alcance local descrito con sus operandos, sin garantizar la aceptación ante la DNIT. Las parciales requieren datos o escenarios adicionales. Se separan las revisiones orientativas y las pendientes.

Las referencias MT corresponden al Manual 150 y las NT al número de nota. Ver [documentos oficiales](official-sources.md) y [métodos de prueba](../../Tests/ParaguayTests.cs). Los nombres abreviados indican métodos o clases de [validación](../../backend/Validators/Paraguay) y [comparación](../../backend/Comparators/SifenComparator.cs). FE es factura, AFE autofactura, NC y ND notas de crédito y débito y NR nota de remisión.

| Regla y campo | Código relacionado | Fuente | Validador | Tipo | Prueba | Estado |
| --- | --- | --- | --- | --- | --- | --- |
| Selección del formato y dVerFor | — | MT AA002 | Validate | DE | Version | Completa |
| Longitud y alfabeto del identificador | — | XSD tCDC | Cdc | DE | InvalidId | Completa |
| Correspondencia de 11 segmentos con cabecera | 1000 | MT §10.1 | Cdc | DE | ValidUnsigned, InvalidField | Completa |
| DV de DE/@Id y dDVId | 1003 | MT §10.2 | Dv | DE | OfficialId, Samples | Completa |
| Positividad de dCodSeg y diferencia con número | — | MT §10.3 | Header | DE | InvalidField | Completa |
| Descripción del tipo de DE | 1100 | MT C003, XSD | Header | DE admitido | InvalidField | Completa |
| Número de timbrado, establecimiento, punto y documento | — | XSD grupo C | Header | DE | InvalidField | Completa |
| Formato de fecha de emisión y firma | — | MT A004, D002 | Header | DE | InvalidField | Completa |
| Emisión desde dFeIniT | 1103 | MT C004b, NT 1 | Header | DE | Samples | Completa |
| Formato de RUC y DV del emisor | 1253 | MT D102, tRuc | Ruc | DE | Samples | Completa |
| RUC y DV del receptor contribuyente | 1304, 1309 | MT D206 y D207 | Parties | DE | InvalidField | Completa |
| Incompatibilidad de campos según naturaleza | 1302–1305, 1311, 1334 | MT D205–210, NT 23 | Parties | DE | Person, GroupRules | Completa |
| Operación B2F y país | 1320 | MT D203 | Parties | DE | Person | Completa |
| Número de identidad obligatorio salvo B2F | 1314 | NT 23 D210 | Parties | DE | Person | Completa |
| Umbral de innominado desde enero 2025 con transacción conocida | 1321 | NT 24 | Parties | FE | Person | Completa |
| Motivo y descripción de emisión de nota | 1450–1452 | MT E400–402 | Associations | NC, ND | Notes, ValidUnsigned | Completa |
| Presencia de documento asociado | 2400 | NT 23 H001 | Associations | NC, ND, AFE | Notes | Completa |
| CDC obligatorio electrónico y excluido en impreso o constancia | 2402, 2418 | MT H004 | Associations | DE | Notes, Printed | Completa |
| Código de moneda | — | XSD Monedas | Commercial | FE, NC, ND | InvalidField | Completa |
| Condición global o por ítem y exclusión en PYG | 1207–1210 | MT D017–018 | Commercial | FE, NC, ND | Exchange, GroupRules | Completa |
| Importe en guaraníes con cambio global | 2385 | MT F023 | Totals | FE, NC, ND | Exchange | Completa |
| Unidad de medida del ítem | — | XSD tcUniMed | Product | DE con ítems | InvalidField | Completa |
| Bruto por cantidad | 1859 | MT E727 | Product | FE, NC, ND | InvalidField | Completa |
| Neto ordinario con descuentos y anticipos | 1853 | MT EA008 | Product | FE, NC, ND | InvalidField, MissingOperands | Completa |
| Proporción y tasa por afectación | 1904–1908 | MT E733–734 | Product | IVA | Tax, InvalidField | Completa |
| Base de IVA incluido, incluso parcial | 1909–1911 | NT 13 E735 | Product | IVA | Tax, Samples | Completa |
| Base exenta del ítem | 1921 | NT 13 E737 | Product | IVA | Tax, InvalidField | Completa |
| IVA liquidado por ítem | 1912, 1913 | MT E736 | Product | IVA | Tax | Completa |
| Agregación de exentos y exonerados | 2353, 2355 | MT F002–003, NT 13 | Totals | IVA | InvalidField | Completa |
| Subtotales a 5 y 10 por ciento | 2357, 2359 | NT 13 F004–005 | Totals | IVA | InvalidField | Completa |
| Total de los cuatro subtotales presentes | 2362 | MT F008 | Totals | FE, NC, ND | Samples, MissingOperands | Completa |
| Descuento particular y global ponderados y suma | 2363, 2383, 2364 | NT 1 F009, F033, F011 | Totals | FE, NC, ND | InvalidField | Completa |
| Anticipos ponderados y suma | 2384, 2387, 2388 | NT 1 F034–035, F012 | Totals | FE, NC, ND | InvalidField | Completa |
| Total general con redondeo y comisión declarados | 2365 | NT 1 F014 | Totals | FE, NC, ND | Rounding | Completa |
| IVA por tasa y liquidación total con ajustes declarados | 2367, 2369, 2371 | MT F015–017 | Totals | IVA | InvalidField | Completa |
| Bases por tasa y base total | 2373, 2375, 2377 | MT F018–020 | Totals | IVA | InvalidField | Completa |
| Grupos de contado y crédito | 1500, 1550, 1700, 1701 | MT E600–640 | Payments | FE | InvalidField, GroupRules, Installments | Completa |
| XSD local de rDE 150 | — | siRecepDE_v150 | Schema | rDE | Signature, Security | Completa |
| Integridad del perfil XMLDSig admitido | 0140, 0141 | MT XS01–17 | Signature | rDE | Signature | Completa |
| Vigencia del certificado a la fecha de firma declarada | 2450 | NT 16 | Signature | rDE | Signature | Completa |
| Serie y timbrado sin correlatividad ni habilitación | 1110 | MT C010 | Header | DE | Series, InvalidField | Parcial |
| Datos, actividades y domicilios sin padrón ni tablas territoriales actualizadas | 1250 y ss. | MT D100, NT 28 | Parties | DE | InvalidField | Parcial |
| Identidad extranjera, innominados y condiciones históricas | 1300, 1331, 1333 | MT D200, NT 10, 23–24 | Parties | DE | Person, Historical | Parcial |
| Tipo, duplicación y cantidad de referencias, constancias e impresos | 2414, 2415, 2434 | MT H, NT 23 | Associations | NC, ND, AFE | Printed, MultipleReferences | Parcial |
| Receptor, emisor, fusión, moneda y nominación | 2438, 2439, 2441–2443 | NT 10, 15, 23 | SifenComparator | NC, ND | Pair, Comparisons | Parcial |
| Límite de crédito frente a factura sin saldo histórico | 2417 | MT H004d | SifenComparator | NC | Pair, CreditLimit | Parcial |
| Conversión por ítem y agregado, sin cotización oficial | 1854–1858, 2386 | MT E725, EA009, F023 | Product, Totals | FE | Exchange, ItemCurrency | Parcial |
| Pagos, cuotas, vencimientos y entregas, sin conciliación multimoneda | 1550–1557, 1700–1751 | MT E605–650 | Payments | FE, AFE | Installments | Parcial |
| Tratamientos especiales, remisión y autofactura | 1200–1205, 1850, 1851, 2351 | MT D010, E720, F001 | Commercial | AFE, NR | GroupRules, SpecialTypes | Parcial |
| Parámetros QR sin CSC ni verificación de hash | 2500, 2501 | MT §13.8, NT 10 | Qr | rDE | Signature, Security | Parcial |
| Interpretación de resultados sin XSD de cada servicio | 0260, 0300, 0361, 0362, 0600 | MT §9, §12 | SifenResponses | WS | States, MixedLot, Unknown | Parcial |
| Registro y fechas de eventos, sin validar todas las secuencias | 4001 | MT §11 | SifenResponses | Eventos | EventRequest | Parcial |
| Comparación de cantidades e importes de notas parciales | — | Contexto comercial | SifenComparator | NC, ND | Pair | Orientativa |
| Cronología y redondeo a múltiplos de 50 | — | MT grupo F | Header, Totals | FE | InvalidField | Orientativa |
| Autorización, duplicados, timbrado activo y plazo de envío real | 1001, 1002, 1005, 1104 | MT §12 | Servicio externo | DE | — | Pendiente |
| Confianza del certificado, revocación y secreto QR | — | MT firma y QR | Requiere autoridad o secreto | DE | — | Pendiente |
| ISC, regímenes y versiones sin validación especializada | — | MT, XSD futuro | Sin motor dedicado | Otros | — | Pendiente |
