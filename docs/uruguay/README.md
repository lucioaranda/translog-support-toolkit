# Uruguay · DGI

Usar la [ejecución local](../../README.md) en un entorno privado. Desde Inicio, «Revisar RUT, CAE e IVA» permite filtrar los hallazgos por categoría. En «Factura y nota parcial de Uruguay» comparar el monto y la referencia en ambos sentidos. Los acuses muestran lo declarado, sin verificar recepción efectiva, existencia de contribuyentes ni autorización.

```sh
curl 'http://localhost:5050/api/dgi/errors?q=E04'
curl -F original=@frontend/public/examples/uy-sobre.xml http://localhost:5050/api/xml/analyze
curl -F original=@frontend/public/examples/uy-factura.xml -F compared=@frontend/public/examples/uy-rechazado.xml http://localhost:5050/api/xml/compare
```

El endpoint de catálogo busca todas las palabras, sin distinguir mayúsculas. Mantener código y contexto juntos. Hay 106 entradas y 93 identificadores distintos, **incluidos** 34 valores E27–E60 de significado acordado entre partes. Excluyendo ese rango quedan 59 identificadores, de los cuales nueve de sobre carecen de relación inequívoca con una glosa en la fuente. No interpretar el recuento como cantidad de rechazos de DGI.

| Contexto de DGITypes | Entradas |
|---|---:|
| EstadoACKRepType | 3 |
| EstadoACKSobreType | 3 |
| EstadoACKCFEType | 4 |
| RechazoRepType | 7 |
| RechazoSobreType | 9 |
| RechazoCFE_DGIType | 15 |
| ObsCFCType | 12 |
| RechazoCFE_PartesType | 53 |

ACKCFE por sí solo no acredita al remitente. Cuando el mismo código tiene también acepción comercial se debe verificar el origen del acuse y consultar el catálogo por contexto. E20–E60 se consultan en el contexto entre partes. Un código desconocido conserva la glosa depurada. El estado AE significa recibido. AS se refiere al sobre y AR al reporte. Ninguno basta para inferir la aprobación de todos los CFE.

## Tipos e importes

[Tipos por código](../../backend/Catalogs/Uruguay/document-types.json) según tabla A. Los tríos son comprobante, nota de crédito y nota de débito. Hay 21 tipos electrónicos y 21 de contingencia en la columna CFC.

| Familia | CFE | CFC |
|---|---|---|
| e-Ticket | 101–103 | 201–203 |
| e-Factura | 111–113 | 211–213 |
| e-Factura exportación | 121–123 | 221–223 |
| e-Remito exportación | 124 | 224 |
| e-Ticket cuenta ajena | 131–133 | 231–233 |
| e-Factura cuenta ajena | 141–143 | 241–243 |
| e-Boleta de entrada | 151–153 | 251–253 |
| e-Remito | 181 | 281 |
| e-Resguardo | 182 | 282 |

- RUT de emisor y receptor tipo 2 nacional. Doce dígitos. Multiplicar los primeros once por 4,3,2,9,8,7,6,5,4,3,2 y comparar el último con (11 − suma módulo 11) módulo 11. Resultado 10 incompatible. Se marca como orientativo porque la fuente primaria consultada exige el dígito pero no detalla el algoritmo.
- Serie de una o dos letras ASCII mayúsculas o dígito 1–9 seguido por letra. Número entre 1 y 9999999. Comparar con DNro y HNro inclusivos y la emisión con FecVenc. CAE_ID positivo de hasta once dígitos como control local. No se puede cotejar titular, serie habilitada, saldo ni vigencia externa con el bloque CAEData aislado.
- Importes en moneda declarada, decimal con punto. Si es distinta de UYU revisar factor positivo a pesos. Forma de pago 1 contado, 2 crédito. Ítem simple igual a cantidad por precio menos DescuentoMonto más RecargoMnt. No reconstruir descuentos globales ni bases con precios brutos a partir de esta fórmula.
- IVA mínimo 10 % y básico 22 % desde 01/10/2011 en la tabla B consultada. Neto por tasa declarada dividido por 100. MntTotal suma A112–118 y A121–123 informados. Si falta la contrapartida de IVA básico o mínimo se indica que la suma está incompleta. MntPagar suma total, retención y no facturable, con componentes opcionales ausentes a cero. Para suma negativa se admite también cero. Se excluyen boletas de esta última comprobación.
- Retenciones del resumen agrupadas según CodRet. Prefijo 2181 para créditos fiscales, resto para retenido. Base por tasa sobre 100 en detalle solo orientativa. Sin clasificación tributaria completa.
- La alerta aritmética usa diferencia absoluta mayor que 0,01 en la unidad comparada, umbral de soporte sin valor normativo. No supone redondeo oficial. Los escalares de extracción se limitan a 512 caracteres, los decimales a magnitud 10¹⁷ y los productos a cantidad de hasta 10¹⁰ y precio de hasta 10¹⁵. Valores fuera del alcance requieren revisión.

## Comparación y privacidad

La clave combina emisor, tipo, serie y número. Se comparan originales por identidad, acuses individuales por clave y notas con una referencia explícita en ambos órdenes. Los importes distintos pueden reflejar un ajuste parcial. Las referencias globales, múltiples o ambiguas requieren revisión manual. Ítems y referencias se comparan por posición dentro del par. La tabla estructural conserva diferencias de contenedores, prefijos normalizados y campos adicionales. Ver [cobertura](coverage.md) y [ejemplos](examples.md).

No enviar XML reales a terceros. La copia y el CSV incluyen datos aunque se filtren los resultados. La API conserva en memoria la representación depurada, que puede incluir identificadores y texto libre. Nunca usarla para reconstruir una firma. No se consultan URLs de QR, esquemas externos, padrones ni servicios fiscales.

## Futuras equivalencias de Translog

Seguir el modelo de [Chile](../chile/README.md). Usar país, tipo, versión y ruta normalizada como clave, conservar índices de línea como instancia. Un futuro enriquecedor de Issue podrá adjuntar solo equivalencias confirmadas y su evidencia, sin cambiar el diagnóstico fiscal.

| Atributo | Ejemplo |
|---|---|
| País, tipo, versión | Uruguay, 111, 1.0 |
| Ruta y campo | CFE/eFact/Encabezado/Totales/MntTotal · MntTotal |
| Descripción fiscal | Total A124 |
| Pantalla, sección, etiqueta | Pendientes |
| Tabla, columna, tipo de dato | Pendientes |
| Origen, transformación, fórmula y relaciones | Pendientes de verificación en Translog |
| Evidencia, fecha de verificación | Pendientes |
| Certeza | Pendiente |

Origen directo, calculado, concatenado, transformado, relacional, condicional, constante o generado automáticamente. Certeza pendiente, probable o confirmada. La fórmula fiscal no prueba cómo calcula un sistema interno. No existe conexión SQL.
