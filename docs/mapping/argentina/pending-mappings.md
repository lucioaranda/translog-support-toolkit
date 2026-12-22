# MAP-001 · Pendiente de validación

La [fase 7 del roadmap](../../audit/implementation-roadmap.md) sigue abierta. Para ampliar el diccionario, registrar versión de Translog, período, responsable de revisión, evidencia anonimizada y contraejemplos según la [guía de integración](../../audit/translog-integration-readiness.md).

- **Cobertura fiscal.** Relevar facturas E y notas de exportación, MiPyME, NC y ND B, percepciones, tributos, ImpTrib, ImpOpEx e IVA con varias alícuotas. Completar TypeDoc y otras condiciones de IVA. Verificar los códigos internos sin AFIP_CODE antes de proponer equivalencias.
- **Monedas.** Obtener XML transmitidos en moneda extranjera y comprobar familias original y principal, CanMisMonExt, cotización, escala y redondeo. Identificar dónde se guarda la opción de Contabilidad para moneda legal u original.
- **Fechas y numeración.** Confirmar la fuente de CbteFch, el siglo, Concepto, FchServDesde, FchServHasta y FchVtoPago. Verificar cuándo se usa Internal_Num.
- **Asociaciones.** Contrastar ambas vías simultáneas, precedencia, anulaciones, múltiples aplicaciones y facturas con CodNum repetido. Confirmar origen y contexto fiscal del CUIT asociado.
- **Integración.** Faltan pantallas, controles, versiones de esquema y revisión de cardinalidades. El comparador completo XML contra BD y el acceso directo a BD quedan fuera de 7A. Ninguna observación habilita validaciones bloqueantes ni auditoría contable.
