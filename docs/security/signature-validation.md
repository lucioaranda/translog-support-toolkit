# Uruguay · lectura de dgi.signatures

Cada entrada identifica un documento, cantidad de firmas XMLDSig directas, motivo y comprobaciones. Leer el detalle por separado del XSD. En un EnvioCFE se distingue el sobre de cada CFE. Una firma del contenedor nunca se atribuye a sus hijos. Tampoco se extrae un CFE anidado para volver a serializarlo y cambiar su contexto.

| Campo | Qué significa Verificado |
|---|---|
| structure | Se pudo cargar la estructura de firma esperada |
| coverage | Se reconoció la referencia a la raíz original completa. No prueba el digest |
| profile, algorithm | Coincidencia con el subconjunto técnico local identificado |
| signatureIntegrity, documentIntegrity | SignedXml.CheckSignature con el certificado incluido confirmó conjuntamente firma y referencias |
| certificateTime | El instante UTC del análisis está en el intervalo del certificado. No se reconstruye la fecha de firma |
| trust, revocation, signerIdentity, authorization | Siempre NoVerificado. No hay cadena, CRL, OCSP, cotejo del firmante ni autorización fiscal |

**Invalido** indica fallo comprobado en esa dimensión. Si falla la comprobación conjunta, signatureIntegrity falla y documentIntegrity queda Indeterminado porque no se aísla el motivo. **Ausente** indica que falta el elemento. **NoAplicable** se usa para un sobre sin firma directa. **NoVerificado** señala un control no ejecutado. **PerfilNoSoportado** indica algoritmo o transformación no admitida. **Indeterminado** señala ambigüedad o falta de evidencia. Una firma íntegra con un certificado autofirmado o vencido sigue sin acreditar identidad o validez fiscal.

## Subconjunto técnico

Una firma directa única en la raíz, una referencia URI vacía, transformación enveloped y opcionalmente canonicalización C14N inclusiva o exclusiva sin comentarios. Para SignedInfo también se admiten ambas canonicalizaciones sin comentarios. Pares RSA-SHA256 con SHA256 y RSA-SHA1 con SHA1 solo para lectura histórica. No usar SHA1 para nuevas firmas. Se requiere un certificado X.509 DER único incluido en base64. Se preservan espacios del original y se desactiva el resolutor.

Se evita afirmar integridad ante referencias externas, fragmentos, múltiples firmas, identificadores duplicados, adenda, destino ambiguo o firma anidada. Los certificados no interpretables dejan comprobaciones pendientes. No se descargan recursos ni se llama a DGI.

## Evidencia oficial y límites

[Índice de DGI](https://www.efactura.dgi.gub.uy/principal/ampliacion_de_contenido/documentos-de-interes?es), consulta del 21/12/2026 según reloj del entorno. Fechas de edición de los documentos consultados.

| Documento | Sección | Alcance |
|---|---|---|
| [CFE 25.2](https://www.efactura.dgi.gub.uy/files/formato_cfe_v25-2-pdf?es) · 28/04/2026 | p. 73, zona I | XML Digital Signature sobre el CFE salvo zona J, adenda. Datos de emisor y serie del certificado |
| [CFE 24](https://www.efactura.dgi.gub.uy/files/formato_cfe_v24-pdf?es) · 30/06/2023 | zona I | Antecedente de la exclusión de adenda |
| [Sobre 05](https://www.efactura.dgi.gub.uy/files/Formato_Sobre_v05_pdf?es) · 10/06/2024 | p. 6, A20 y B | Certificado público para comprobar los CFE, vigencia, revocación y autorización al generar. De 1 a 250 comprobantes |
| [Reporte 13.2](https://www.efactura.dgi.gub.uy/files/formato_reporte_cfe_v13_2-pdf?es) · 30/06/2023 | zona C | Firma XML del reporte completo |
| [Respuestas 19](https://www.efactura.dgi.gub.uy/files/formato_mensajes_respuesta_v19-pdf?es) · 25/11/2025 | 3.3 y 3.4 | Firma del mensaje de respuesta completo |

Estas fuentes no bastan para acreditar una lista exhaustiva de algoritmos vigentes por versión ni la resolución de referencias anidadas. Se necesitan perfiles oficiales precisos y casos de interoperabilidad, anclas de confianza mantenidas, evidencia temporal y fuentes de revocación y autorización antes de ampliar las conclusiones.
