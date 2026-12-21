# Fase 6C · Equiparación por capacidad

Base 84b5e2c, 437 pruebas. Se mantienen los contratos HTTP, CSV, dependencias, seguridad local y [límites de 6B](../phase-6b/README.md). Los diagnósticos se incorporan en issues y en los controles existentes.

| Capacidad | Argentina | Paraguay | Chile | Uruguay |
|---|---|---|---|---|
| Procesamiento local y comparación estructural | Completa | Completa | Completa | Completa |
| Identificación y comparación fiscal | Parcial | Parcial | Parcial | Parcial |
| Esquemas de operación | WSDL parcial, validación integral pendiente | XSD 150 parcial | XSD DTE parcial | XSD local parcial |
| Códigos y vigencias | Parcial por servicio | Parcial por protocolo | Parcial por contexto | Parcial por edición |
| Importes y consistencia | Orientativa | Orientativa | Orientativa | Orientativa |
| Integridad de firma | No aplica a WSFEv1 analizado | Parcial | Parcial | Parcial |
| Autenticidad FRMA | No aplica | No aplica | Pendiente | No aplica |
| Reporte diario DGI | No aplica | No aplica | No aplica | Parcial |
| Autorización fiscal en línea | Fuera de alcance | Fuera de alcance | Fuera de alcance | Fuera de alcance |

Completa se refiere al alcance local admitido. Parcial indica perfiles o datos faltantes. Orientativa requiere revisión del operador.

## Hallazgos y fuentes

**FIS-UY-003 · resuelto para consistencia interna.** [Reporte diario DGI 13.2](https://www.efactura.dgi.gub.uy/files/formato_reporte_cfe_v13_2-pdf?es), pp. 19–21, C26–30 y C41–46. La tabla de tipos procede de las 42 enumeraciones de ReporteDiarioCFE.xsd local. Por tipo y serie A–ZZ se ordenan intervalos de 1 a 9 999 999, sin expandirlos. Cada extremo cuenta. Se señalan duplicados, solapamientos y anulados fuera de utilizados. C26 y C28 se contrastan por separado contra sus rangos. C29 = C26 − C28. Una nota de crédito no se cuenta como anulación. CFC usa C30, sin rangos CFE. Los contadores de la otra modalidad solo pueden omitirse o valer cero. Una tabla incompleta no autoriza inferir folios faltantes. No hay cruce con archivos históricos ni verificación de recepción DGI. El lector conserva sus límites locales aunque el formato admita más repeticiones.

**FIS-CL-001 · mitigado.** [Instructivo SII 28/10/2021](https://www.sii.cl/factura_electronica/factura_mercado/instructivo_emision.pdf), anexo 2. Se distinguen estructura CAF/DA, rango declarado y codificación de FRMA de la integridad FRMT con clave RSA incluida. Una estructura ambigua impide confirmar FRMT. Un folio en rango no concede autorización. FRMA permanece indeterminada hasta contar con claves SII de procedencia verificada por IDK, vigencia y vectores oficiales. [Honorarios](../../chile/README.md) requiere perfil independiente, contrato oficial versionado y muestras anonimizadas con resultados conocidos. No se presume compatibilidad DTE.

**Argentina.** El [WSDL de homologación](https://wswhomo.afip.gov.ar/wsfev1/service.asmx?WSDL) permitió consultar las descripciones de operaciones. La descarga directa del XML devolvió 403, sin cotejo exhaustivo de tipos. Para FECAESolicitar con FeCabReq y FeDetReq únicos se contrasta CantReg con 1–9998 y con el número de FECAEDetRequest según [WSFEv1 v4.8](https://www.arca.gob.ar/ws/documentacion/manuales/manual-desarrollador-ARCA-COMPG.pdf#page=40), 10001/10002. No se infiere el máximo operativo del servidor. FECompConsultar se limita a lectura de resultado. CAEA informativo, solicitud, consulta y sin movimiento tienen contexto de mensajes, sin validación completa de sus contratos. Parámetros, último autorizado y diagnóstico del servicio no se tratan como solicitudes CAE.

**Paraguay.** [MT 150 y NT 21/24](../phase-6b/source-verification.md#paraguay). Se evita seleccionar una revisión ante dFecProc duplicada en el mismo ámbito o sustituir una fecha local vacía por la del lote. Se mantiene la glosa y no se agregan vigencias sin evidencia. Quedan pendientes las cronologías por ambiente y servicio.

## Verificación

462/462 aprobadas, 25 nuevas, cero fallidas y omitidas. [ParityTests](../../../Tests/ParityTests.cs) cubre las 42 correspondencias locales, intervalos, series, anulaciones, CFC, confianza y ambigüedades en firmas, cantidades CAE y fechas SIFEN. Se corrigió la atribución de errores a fragmentos sin CantReg detectada en la primera suite completa. Cobertura de Api con Code Coverage en formato Cobertura, 92,87 % de líneas y 79,98 % de ramas. VSTest advirtió sobre su directorio temporal, pero se obtuvo el XML en el directorio explícito.

Pasaron dotnet restore, build (sin advertencias), test, format whitespace --no-restore --verify-no-changes y list package --vulnerable --include-transitive. En frontend pasaron npm ci, npm run build, npx prettier --check src smoke.mjs, npm audit y npm run smoke con Chromium y servicios locales. Sin vulnerabilidades notificadas. git diff --check sin diferencias de formato. Auditoría original intacta.
