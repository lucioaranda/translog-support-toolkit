# Fase 6B · Exactitud fiscal y comparación

Base `75d91af53eb0f4911dde4b1b282272e7d0ffd913` tras el PR #6. Rama `feature/phase-6b-fiscal-accuracy`. [Auditoría original](../../audit/README.md) sin cambios. Se mantienen los DTO y las rutas. Los clientes reciben una clave adicional en data, nuevas advertencias, motivos corregidos y filas de comparación por línea. No usar textos ni recuentos como identificadores estables.

[Registro detallado y reproducción](findings-status.json) · [Fuentes y excepciones](source-verification.md) · [Verificación y rendimiento](verification-results.md)

| ID | Estado | Corrección | Evidencia | Límite |
|---|---|---|---|---|
| FIS-UY-001 | Mitigado | Interpretación condicional separada de la glosa y del esquema. | E04 firma y E03 CAE. Una glosa diferente suspende el consejo específico. | Faltan acuses históricos etiquetados y remitente autenticado. |
| CMP-001 | Resuelto | Emparejamiento por línea y registro completo con multiplicidad. | La permuta genera dos diferencias QtyItem. 1 y 1.00 conservan diferencia estructural. | No rastrea identidad comercial tras renumerar. |
| FIS-UY-002 | Mitigado | Agrupación por indicador, ajustes asignados y división para bruto. | Base 100 frente a 200 e IVA 22 frente a 44. Ajustes de 10 dan 90 y 110. | Perfiles especiales e indicadores no soportados se omiten con aviso. |
| FIS-AR-001 | Resuelto | Control decimal en solicitudes, sin exigir cotización en respuestas. | PES con 2 declara 10039 y esperado 1. Se cubren cero, ausencia y texto. | Sin cotización oficial ni historia completa. |
| ARC-001 | Resuelto | Selección por evidencias y suspensión ante conflictos. | Obs no desplaza al CFE en ningún orden. Mezcla CFE/DTE sin análisis fiscal. | Identificación heurística de formatos soportados. |
| FIS-PY-001 | Resuelto | Advertencia por presencia, formato y vigencia contextual. | D221 sin D222 señala ruta y fuente. Par completo sin advertencia de presencia. | Sin tabla territorial verificada ni certeza de fecha de procesamiento. |
| FIS-AR-002 | Resuelto | Se elimina la coincidencia universal por código único. | 700 se interpreta en CAEA informativo y no en CAE, consulta o fragmento genérico. | Operaciones no reconocidas requieren revisión. |
| CMP-002 | Resuelto | Se elimina la asociación por existir una sola factura. | 503 frente a 504 sin cotejo fiscal en ambos órdenes. | Una clave sin emisor verificado solo identifica candidato. Sin saldo histórico. |
| FIS-PY-002 | Mitigado | Resolución por servicio y dFecProc con alternativas ante empate. | 1321 selecciona NT 21 en 2024 y NT 24 desde 2025. Sin fecha no elige revisión. | Sin cronología exhaustiva por servicio y ambiente. |
| TEST-001 | Parcialmente resuelto | Aserciones por significado, campos, rutas, vigencia y ausencia de atribuciones erróneas. | 31 de 33 casos iniciales fallaron en la base. La rama final incluye 45 casos nuevos. | Se cubrió el alcance 6B. Persisten pruebas históricas de otras reglas. |

## Reproducción manual

Usar [ejecución local](../../security/local-deployment.md) y frontend/public/examples. Los XML son sintéticos y deliberadamente incompletos. En Analizar XML cargar uy-rechazado, fase6b-base, fase6b-bruto, fase6b-pes, fase6b-distrito y fase6b-ambiguo. En Comparar XML cargar fase6b-repetido frente a fase6b-intercambio y arca-factura frente a fase6b-nota. Repetir en orden inverso. Consultar E03, E04, 1321 y 700 con sus ámbitos en los catálogos. Ver los casos con datos en memoria en [FiscalRegressionTests](../../../Tests/FiscalRegressionTests.cs).

## Operación y reversión

Mantener el modo local. Ninguna coincidencia prueba autenticidad, validez fiscal, autorización o saldo. La clasificación condiciona qué reglas se ejecutan. Por eso una identificación ambigua puede reducir la cantidad de diagnósticos fiscales. Las diferencias de producto pueden aumentar filas de CSV y cambiar filtros.

Antes de integrar, volver a main con el árbol limpio. Después, revertir el commit de integración en una rama nueva con git revert -m 1 si main es el primer padre, o revertir el squash. Probar backend y frontend juntos y revisar mediante PR. La reversión reintroduce los defectos documentados.

Para 6C se necesitan reglas de conciliación de reportes y contingencia DGI, material oficial de confianza para FRMA del CAF chileno y contratos WSDL por operación. Honorarios requiere evaluar un perfil separado. No hay implementación de 6C.
