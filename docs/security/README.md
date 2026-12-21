# Seguridad y privacidad · Fase 6A

Para una estación de trabajo de confianza y un operador local. Se consideran entradas XML no confiables, enlaces y páginas de terceros, configuraciones que exponen puertos, registros compartidos accidentalmente y conclusiones incorrectas sobre firmas. Un proceso local, una extensión privilegiada o un administrador del equipo pueden acceder a datos. No hay aislamiento entre usuarios del sistema.

## Seguimiento de la [auditoría original](../audit/)

Base `d70aee66b176c01b9cda4149389808fa2e9882ba`. Las tres correcciones y sus pruebas corresponden a [7448c61](https://github.com/lucioaranda/translog-support-toolkit/commit/7448c61). Ver [resultados y reproducción](verification-results.md).

| Hallazgo previo | Cambios y archivos | Evidencia | Estado y límite |
|---|---|---|---|
| SEC-001 · el registro HTTP de ASP.NET incluía q | Lista de campos y filtro de categorías en backend/Program.cs y backend/Services/LocalSecurity.cs. Mensajes fijos en frontend/vite.config.ts y aviso en frontend/src/components/ArcaCatalog.tsx | Tests/LocalSecurityTests.cs incluye LoggingSecurityTests, excepción simulada y marcadores. Comprobación directa y con proxy | **Resuelto** para los [registros controlados](logging-policy.md). El navegador y herramientas externas pueden retener URL |
| SEC-002 · sin autenticación, la interfaz dependía del arranque | Mismos puntos de entrada y middleware, límites en backend/Controllers/XmlController.cs y cancelación en backend/Services/Analysis.cs | LocalSecurityTests, sockets, arranques rechazados y recuperación tras 429 | **Resuelto** para [modo local](local-deployment.md). [Acceso compartido](network-security.md) bloqueado, sin autenticación local |
| SEC-003 · diagnóstico informativo agrupado sin alcance individual | backend/Validators/Uruguay/DgiSecurity.cs, backend/CountryAnalyzers/Uruguay.cs, backend/DTOs/DgiReport.cs, backend/Program.cs, frontend/src/components/DgiDetails.tsx y frontend/src/interfaces/report.ts | Tests/UruguaySignatureSecurityTests.cs y frontend/smoke.mjs. Separación de sobre y comprobantes | **Mitigado**. [Perfil parcial](signature-validation.md), sin cadena de confianza ni revocación |

Revisar los [límites XML y la privacidad de los informes](xml-security.md) antes de usar datos empresariales. Mantener los servicios apagados cuando no se usan.
