# Procedencia y actualización

Consulta del 20/12/2026 según el reloj del entorno. [Portal de facturación electrónica de DGI](https://www.efactura.dgi.gub.uy/) y gub.uy devolvieron HTTP 403 desde esta red. Se consultaron documentos de DGI preservados en [factible, revisión fija](https://github.com/olagopirez/factible/tree/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec). No fue posible certificar la última publicación, fechas de entrada en producción ni vigencia actual. Las fechas siguientes corresponden a los documentos. Verificar contra el portal antes de usar como referencia normativa.

| Documento | Edición | Uso |
|---|---|---|
| [Formato de los CFE](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/Formato_CFE_v25-2.pdf) | 25-2, 28/04/2026 | Zona A, campos 1–13, 40, receptor y 110–130. B24, F, G, H e I. Representación impresa, sello digital. Tablas A y B, pp. 86–87 |
| [Esquemas](https://github.com/olagopirez/factible/tree/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/xsd) | Paquete 1.44.2 según version.txt.xsd | DGITypes, CFEType y raíces indicadas en el manifiesto. Las fechas y versiones internas de cada fichero son independientes. |
| [Servicios web externos, recepción](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/ws-externos-recepcion.pdf) | 1.1, 23/05/2013, histórica | Métodos y casos SOAP de Datain/Dataout con xmlData |
| [Servicios web externos, consultas](https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/ws-externos-consultas.pdf) | 1.9, 13/05/2024 | p. 6, consulta de estado. Su respuesta no permite atribuir por sí sola un CFE sin la solicitud. |
| [Rut.cs en UruFactura](https://github.com/MathiasGonzalez/UruFactura/blob/acd87ff41e9ac75c238d2ae8d941185082438d71/src/UruFactura/Rut.cs) | Referencia técnica secundaria, revisión acd87ff | Ponderadores del módulo 11. Pendiente de contrastar con publicación oficial del algoritmo. |

SHA-256 del PDF de formato consultado, no redistribuido en este proyecto, `4624de44791edb7c7f687210958db3e2afe7b230f995e575588a78cc23f381c6`. Los diez XSD coinciden byte a byte con [otra copia de los esquemas](https://github.com/MathiasGonzalez/dgi-simulador/tree/64ec548753425ad581ad30a83369515a3fff21ee/src/DgiSimulador/Esquemas). La concordancia de dos copias no autentica su origen.

## Manifiesto SHA-256

Desde la raíz, ejecutar `sha256sum backend/Schemas/Uruguay/*.xsd` y contrastar con los siguientes valores.

```
87a27da2cca8b83ac050f5384bc59bcfb2696ebdec38044089b44830fea83011  backend/Schemas/Uruguay/ACKCFE_DGI.xsd
184e9d3ed5f328b87cab984bcbd7399661991f6cb7ce00786a3daf0f4cfcc3c2  backend/Schemas/Uruguay/ACKRepDiario.xsd
d22a706e5492c567075617c8613c26576962d70d6f143e06692cbec753029ed5  backend/Schemas/Uruguay/ACKSobre.xsd
e08d9cd95f9128d065fdbfdcccd2d3eaef99604561c8711fdb5587362681af21  backend/Schemas/Uruguay/CFEDGI.xsd
81d718fa26bba9908d45cf05af47fa6d41bdedc0906f995628820f051f5f9ce5  backend/Schemas/Uruguay/CFEType.xsd
5bbc462de995acc26c572e5392c5604539b76b6645e4677d06aba84347205769  backend/Schemas/Uruguay/DGITypes.xsd
38b411942eda7c229cf4048965654245ba6218f6079a00acfcbe1804e8daa58f  backend/Schemas/Uruguay/EnvioCFE.xsd
0c87a0d533025d48680da966bb007967c16ff44ab76ba65ac8089d7452fbb06b  backend/Schemas/Uruguay/ReporteDiarioCFE.xsd
a7401e4126ea13975a444f418a173c1ed16785d85b70135728c39f2d74a3aaf9  backend/Schemas/Uruguay/xenc-schema.xsd
35cf8197da812c85e40d57891b35c94187569ed474a2dac813ce5090dafcd35c  backend/Schemas/Uruguay/xmldsig-core-schema.xsd
```

## Mantenimiento

1. Obtener el paquete publicado por DGI y verificar disponibilidad, redistribución, vigencia en pruebas y producción. Preservar bytes originales y registrar nuevos hashes. Revisar dependencias de include/import y mantener la resolución limitada al directorio de esquemas locales. El esquema CFEDGI describe el documento aislado para uso DGI sin adenda.
2. Contrastar Tabla A con document-types.json y las anotaciones y enumeraciones de DGITypes con dgi-errors.json. Preservar códigos de texto y una fila por contexto. R07 se documenta en la anotación pero falta en la enumeración. S01–S08 y S20 tienen listas separadas de códigos y glosas, por lo que no se emparejan por orden. E27–E60 no tienen significado universal. No convertir una alerta propia en rechazo oficial.
3. Las descripciones transcritas se separan de la gravedad, agrupación y guías técnicas de soporte. Cambiar reglas y pruebas junto con la matriz e indicar excepciones por versión. Volver a compilar, probar y reiniciar la API. No actualizar catálogos desde XML recibidos.

## Actualización 6B

Para motivos de respuesta se consultaron las tablas funcionales oficiales de [Mensajes v19](https://www.efactura.dgi.gub.uy/files/formato_mensajes_respuesta_v19-pdf?es). Ante discrepancias, conservar la glosa original. Ver [comparación v18, v19, XSD y conciliación CFE](../remediation/phase-6b/source-verification.md). El XSD sigue siendo una copia local sin equivalencia binaria acreditada con el ZIP oficial.
