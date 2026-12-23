# Backlog priorizado

Orden de trabajo por fase. Las fichas completas y sus ubicaciones corresponden a `2f6f7fbdf289aebc2092ad8b10e38b3c43ffd4dd`. El [registro estructurado](findings.json) contiene los mismos casos. Cada ruta se refiere a la raíz del repositorio. Las reproducciones usan copias temporales de frontend/public/examples y los POST del README.

## Fase 6A

### SEC-001 · Las búsquedas fiscales aparecen en los registros

**Media · S · Todos · Seguridad y privacidad** · Confirmado mediante reproducción · Abierto

**Ubicación** Program.MapControllers en `backend/Program.cs L2-19`, `frontend/src/services/api.ts L43-58`.

- **Reproducción** En Production consultar /api/arca/errors?q=10243 y revisar la consola.
- **Evidencia actual** Request starting y Request finished incluyen q=10243. El texto admite hasta 120 caracteres.
- **Impacto** Una glosa pegada por soporte podría quedar en logs y proxies. No se observó información real.
- **Propuesta** Suprimir query en trazas HTTP y proxy, avisar qué buscar.
- **Alternativa** Buscar sobre un catálogo local en el navegador.
- **Riesgo** Perder contexto de diagnóstico.
- **Pruebas** Marcador sintético en los cuatro GET, éxito y 400.
- **Resultado esperado para aceptar** Ningún registro conserva el marcador y sí conserva ruta, estado y duración.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

### SEC-002 · El servicio presupone aislamiento de red

**Media · M · Todos · Seguridad y privacidad** · Confirmado mediante inspección de código · Abierto

**Ubicación** Program.UseSwagger en `backend/Program.cs L2-19`, `backend/Controllers/XmlController.cs L2-16`.

- **Reproducción** Arrancar en Production y pedir /swagger/v1/swagger.json en localhost.
- **Evidencia actual** HTTP 200. Sin políticas de autenticación, autorización ni limitador de frecuencia propios.
- **Impacto** Si se publica sin barrera externa, terceros podrían usar el procesador. No se constató exposición pública.
- **Propuesta** Restringir escucha y acceso, TLS y límites de concurrencia antes de compartir.
- **Alternativa** Mantener uso exclusivo en loopback.
- **Riesgo** Bloquear el proxy de Vite.
- **Pruebas** Perfiles local y compartido con y sin permisos.
- **Resultado esperado para aceptar** El despliegue compartido impide acceso anónimo a documentos y Swagger y conserva el flujo local.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

### SEC-003 · DGI agrupa firmas no verificadas bajo Información

**Media · M · Uruguay · Seguridad y privacidad** · Confirmado mediante inspección de código · Abierto

**Ubicación** DgiSecurity.Inspect / Verify en `backend/Validators/Uruguay/DgiSecurity.cs L66-113`.

- **Reproducción** Seguir la rama de CFE firmado dentro de EnvioCFE y el retorno de perfil incompatible.
- **Evidencia actual** Solo Firma no coincide escala a Error. Firma anidada, múltiple o perfil sin verificar quedan como Información. No hay lista propia de algoritmos de firma y digest.
- **Impacto** La revisión puede omitir la falta de comprobación. No se demostró aceptación de una firma inválida.
- **Propuesta** Separar presencia, cobertura, perfil permitido, integridad, vigencia y confianza por CFE.
- **Alternativa** Mantener solo raíz y destacar el resto como indeterminado.
- **Riesgo** Excluir documentos históricos compatibles.
- **Pruebas** Raíz válida, firma múltiple, anidada y sin perfil reconocido.
- **Resultado esperado para aceptar** Cada identidad muestra si se verificó y por qué, sin atribuir confianza al certificado incluido.
- **Dependencias** Perfil oficial de firma y muestras sintéticas
- **Fuente** Formato CFE 25.2 y perfil de firma por confirmar

## Fase 6B

### FIS-UY-001 · E04 orienta al CAE pese a la tabla de firmas de DGI

**Alta · M · Uruguay · Exactitud fiscal** · Confirmado mediante reproducción · Abierto

**Ubicación** DgiCatalog.Advice / Find en `backend/Services/Uruguay/DgiCatalog.cs L9-22`, `backend/Catalogs/Uruguay/dgi-errors.json L217-264`, `backend/Catalogs/Uruguay/dgi-errors.json L433-458`, `backend/Schemas/Uruguay/DGITypes.xsd L1158-1165`, `Tests/UruguayTests.cs L68-86`.

- **Reproducción** Analizar uy-rechazado.xml y buscar E04 CAE en DGI. Comparar con tabla 4.3 v19.
- **Evidencia actual** El diagnóstico recomienda contrastar CAE. E04 en v19 significa firma inválida. La anotación XSD local y las pruebas usan CAE. También divergen E02, E03, E05, E07 y motivos comerciales.
- **Impacto** Soporte puede pedir una corrección ajena al rechazo.
- **Propuesta** Versionar motivos por emisor y contexto, mostrar el conflicto y conservar la glosa. Revisar las pruebas y guías.
- **Alternativa** Suspender consejos incompatibles hasta aclaración.
- **Riesgo** Reinterpretar acuses antiguos.
- **Pruebas** Tablas 4.2 a 4.4, ambos remitentes, códigos sin definición y versiones desconocidas.
- **Resultado esperado para aceptar** E04 v19 indica firma, E03 v19 refiere al CAE y una revisión incierta no da consejo concluyente.
- **Dependencias** Acuses anonimizados con versión y remitente
- **Fuente** DGI Mensajes v19 §§4.2–4.4 frente a DGITypes 1.44.2

### CMP-001 · La agrupación de productos pierde la relación entre columnas

**Alta · M · Chile · Comparación** · Confirmado mediante reproducción · Abierto

**Ubicación** SiiComparator.Values / Group en `backend/Comparators/SiiComparator.cs L13-26`.

- **Reproducción** En cl-factura.xml duplicar Detalle con NroLinDet 2 e igual código y nombre. Usar cantidades 1 y 2, precios y montos 10000 y 5000. En la copia intercambiar solo cantidades. Comparar.
- **Evidencia actual** Las siete filas Producto indican Igual. Cada columna se ordena por separado. Los diagnósticos aritméticos y las filas XML son independientes.
- **Impacto** Se oculta una diferencia fiscal de línea al filtrar.
- **Propuesta** Comparar multiconjuntos de filas completas y declarar ambigüedad si no hay clave.
- **Alternativa** Mostrar ambos grupos sin cruzarlos.
- **Riesgo** Cambiar el tratamiento de reordenamientos.
- **Pruebas** Permutar filas completas, luego una columna y repetir con impuestos.
- **Resultado esperado para aceptar** Una permuta de cantidades entre líneas distintas nunca figura como igualdad completa.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

### FIS-UY-002 · El IVA de cabecera puede cuadrar con una base distinta del detalle

**Alta · L · Uruguay · Exactitud fiscal** · Confirmado mediante reproducción · Abierto

**Ubicación** DgiValidator.Analyze en `backend/Validators/Uruguay/DgiValidator.cs L74-120`.

- **Reproducción** En uy-factura.xml cambiar Cantidad de 2 a 4 y MontoItem de 100 a 200. Conservar precio 50, IndFact 3 y base 100.
- **Evidencia actual** No aparece aviso de base. Se comprueban ítem y cabecera por separado.
- **Impacto** Puede pasar inadvertido un neto incorrecto aunque cuadre el IVA declarado.
- **Propuesta** Reconstruir A116 y A117 desde B24 por indicador con ajustes globales y modo bruto.
- **Alternativa** Informar expresamente que falta conciliación.
- **Riesgo** Tratar como netos importes brutos o fictos.
- **Pruebas** Tasas mínima y básica, mixto, ajustes y redondeo.
- **Resultado esperado para aceptar** El caso señala base declarada 100 frente a 200 en modalidad neta sin ajustes y explica los casos incompletos.
- **Dependencias** Casos de modalidad bruta y descuentos
- **Fuente** DGI CFE 25.2 pp. 41–42, A116–117

### FIS-AR-001 · Una factura en pesos sin cotización válida queda sin aviso

**Alta · S · Argentina · Exactitud fiscal** · Confirmado mediante reproducción · Abierto

**Ubicación** Argentina.Inspect en `backend/CountryAnalyzers/Argentina.cs L21-45`, `backend/Validators/Argentina/ArcaArithmeticValidator.cs L5-42`.

- **Reproducción** En arca-factura.xml mantener MonId PES y eliminar MonCotiz o sustituir 1 por 0.
- **Evidencia actual** Ambas variantes solo devuelven información y controles correctos, sin diagnóstico de MonCotiz.
- **Impacto** Se omite una inconsistencia explícita de WSFEv1.
- **Propuesta** Aplicar 10039 en solicitudes pertinentes y separar 10038 y 10119.
- **Alternativa** Mostrar una advertencia de revisión si la versión es incierta.
- **Riesgo** Aplicar PES a moneda extranjera o a respuestas.
- **Pruebas** PES con 0, 1 y ausente, divisa con y sin CanMisMonExt.
- **Resultado esperado para aceptar** PES requiere 1 en v4.8 y no se infiere cotización externa.
- **Dependencias** Sin bloqueo identificado
- **Fuente** ARCA WSFEv1 4.8 códigos 10038, 10039 y 10119

### ARC-001 · Un marcador genérico desplaza al perfil del documento

**Alta · M · Todos · Arquitectura** · Confirmado mediante reproducción · Abierto

**Ubicación** Analysis.Read / Argentina.Matches en `backend/Services/Analysis.cs L3-10`, `backend/CountryAnalyzers/Argentina.cs L5-6`, `backend/Program.cs L10-14`.

- **Reproducción** Añadir un hijo Obs con Code 1 a la raíz de uy-factura.xml.
- **Evidencia actual** El CFE de ejemplo pasa de DGI a ARCA y pierde el informe DGI. Es una extensión sintética, sin afirmar validez XSD.
- **Impacto** Un sobre ambiguo puede ocultar controles completos y errores de esquema.
- **Propuesta** Priorizar raíz y espacio reconocidos y registrar conflictos antes de elegir.
- **Alternativa** Requerir selección de perfil ante empate.
- **Riesgo** Perder fragmentos heredados sin namespace.
- **Pruebas** Permutar el registro, probar SOAP y fragmentos mixtos.
- **Resultado esperado para aceptar** La detección no depende del orden y nunca descarta silenciosamente el CFE.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

### FIS-PY-001 · No se exige la descripción del distrito del receptor cuando se informa su código

**Media · S · Paraguay · Exactitud fiscal** · Confirmado mediante reproducción · Abierto

**Ubicación** SifenValidator.Parties en `backend/Validators/Paraguay/SifenParties.cs L24-68`, `backend/Schemas/Paraguay/150/DE_v150.xsd L152-162`.

- **Reproducción** En py-factura.xml cambiar emisión y firma al 10/12/2026, segmento CDC a 20261210 y ambos DV del CDC a 8. Agregar cDisRec=1 al final de gDatRec.
- **Evidencia actual** Con y sin código aparece únicamente la falta de Signature además de XML bien formado. El XSD permite omitir ambos campos por separado.
- **Impacto** Se omite la condición D222 de NT 28.
- **Propuesta** Evaluar D221 y D222 según vigencia y distinguir existencia de correspondencia territorial.
- **Alternativa** Advertencia contextual hasta conocer fecha de procesamiento.
- **Riesgo** Aplicar la edición a envíos anteriores.
- **Pruebas** Pares completos e incompletos y fecha previa.
- **Resultado esperado para aceptar** Un código sin descripción señala D222 en NT 28 sin afirmar validez territorial.
- **Dependencias** Sin bloqueo identificado
- **Fuente** DNIT NT 28 §1.2, producción 04/12/2026

### FIS-AR-002 · La búsqueda de un código único ignora el servicio

**Media · S · Argentina · Exactitud fiscal** · Confirmado mediante reproducción · Abierto

**Ubicación** ArcaCatalog.Lookup en `backend/Services/Argentina/ArcaCatalog.cs L20-30`, `backend/Validators/Argentina/ArcaResponseValidator.cs L8-25`.

- **Reproducción** Analizar FECAESolicitarResponse con Errors/Err, Code 700 y Msg Demo.
- **Evidencia actual** Se muestra la descripción de 700 de CAEA aunque el contexto detectado es CAE.
- **Impacto** La explicación puede corresponder a otra operación.
- **Propuesta** Resolver primero por servicio y admitir solo entradas generales explícitas fuera de él.
- **Alternativa** Presentar candidatos con su contexto.
- **Riesgo** Dejar sin glosa mensajes incompletos.
- **Pruebas** Código 700 en CAE, CAEA y fragmento aislado.
- **Resultado esperado para aceptar** Un contexto incompatible mantiene el mensaje y evita atribución automática.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Catálogo ARCA local, entrada 700 p. 141

### CMP-002 · Una factura única se coteja aunque no coincida la referencia

**Media · S · Argentina · Comparación** · Confirmado mediante reproducción · Abierto

**Ubicación** ArcaComparator.Compare en `backend/Comparators/ArcaComparator.cs L34-73`, `Tests/ArgentinaTests.cs L155-159`.

- **Reproducción** Cambiar Nro 503 por 504 en arca-nota.xml y comparar con arca-factura.xml.
- **Evidencia actual** Asociado/Nro dice Revisar, pero aparecen coincidencias de DocNro y moneda bajo Factura 503 ↔ nota 90.
- **Impacto** Una comparación exploratoria puede interpretarse como un vínculo.
- **Propuesta** Separar candidatos de vínculos probados, comprobar emisor y clave.
- **Alternativa** Conservar cotejo manual marcado en cada fila.
- **Riesgo** Perder ayuda para referencias erróneas.
- **Pruebas** En ambos órdenes con referencia equivocada, múltiple y parcial.
- **Resultado esperado para aceptar** El candidato 503 no se presenta como contraparte confirmada de 504.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

### FIS-PY-002 · Las revisiones de código se resuelven por orden del archivo

**Media · M · Paraguay · Exactitud fiscal** · Confirmado mediante inspección de código · Abierto

**Ubicación** SifenCatalog.Lookup en `backend/Services/Paraguay/SifenCatalog.cs L30-51`, `backend/Validators/Paraguay/SifenResponses.cs L17-44`, `backend/Catalogs/Paraguay/sifen-errors.json L1561-1592`.

- **Reproducción** Buscar 1321 y seguir la llamada desde una respuesta con dFecProc.
- **Evidencia actual** Existen tres fuentes para 1321. Lookup toma LastOrDefault sin recibir fecha de proceso.
- **Impacto** Una glosa moderna puede explicar una respuesta histórica.
- **Propuesta** Seleccionar contexto y vigencia efectiva documentada.
- **Alternativa** Mostrar todas las revisiones si faltan datos.
- **Riesgo** Confundir publicación con producción.
- **Pruebas** Invertir orden, probar fecha previa, posterior y ausente.
- **Resultado esperado para aceptar** La interpretación es estable al reordenar el catálogo y explica empates.
- **Dependencias** Cronología por ambiente
- **Fuente** MT 150 y NT 21 y 24

## Fase 6C

### FIS-UY-003 · Quedan sin conciliar rangos diarios y contingencia

**Media · M · Uruguay · Exactitud fiscal** · Confirmado mediante inspección de código · Abierto

**Ubicación** Uruguay.Inspect en `backend/CountryAnalyzers/Uruguay.cs L27-40`.

- **Reproducción** Seguir Reporte con un RDU_Item y contrastar C26 con la longitud inclusiva del rango.
- **Evidencia actual** Se revisan utilizados frente a emitidos más anulados y extremos invertidos. Falta la suma C43−C42+1 y la distinción CFC en esa rama.
- **Impacto** El recuento puede cuadrar sin corresponder a las series utilizadas.
- **Propuesta** Validar por tipo y serie, incluyendo la excepción de CFC.
- **Alternativa** Mostrar conciliación pendiente.
- **Riesgo** Contar rangos duplicados dos veces.
- **Pruebas** Rangos disjuntos, superpuestos, CFC sin C26 y CFE con hueco.
- **Resultado esperado para aceptar** Se explica cualquier diferencia contra rangos y se conserva la excepción CFC.
- **Dependencias** Sin bloqueo identificado
- **Fuente** DGI Reporte 13.2 C26 y C41–43

### FIS-CL-001 · La autenticidad del CAF queda pendiente

**Informativa · L · Chile · Exactitud fiscal** · Limitación conocida · Pendiente de validación

**Ubicación** SiiValidator.Stamp en `backend/Validators/Chile/SiiValidator.cs L131-158`, `backend/Validators/Chile/SiiSecurity.cs L116-142`.

- **Reproducción** Revisar cl-caf.xml y el texto de Skipped incluso con folio en rango.
- **Evidencia actual** FRMA carece de verificación de confianza. FRMT utiliza la clave declarada.
- **Impacto** El operador debe distinguir rango declarado de autorización.
- **Propuesta** Mantener explícito el límite y evaluar material oficial por versión.
- **Alternativa** Conservar revisión manual.
- **Riesgo** Confundir integridad con confianza.
- **Pruebas** CAF con y sin material de confianza verificado.
- **Resultado esperado para aceptar** El resultado de rango nunca acredita autenticidad ni autorización.
- **Dependencias** Material oficial verificable de SII
- **Fuente** SII Instructivo emisión

## Fase 6D

### ARC-002 · El contrato exige conocer los cuatro países en varias capas

**Media · L · Todos · Arquitectura** · Confirmado mediante inspección de código · Abierto

**Ubicación** Comparator.Compare en `backend/DTOs/Reports.cs L1-6`, `backend/Comparators/Comparator.cs L4-43`, `backend/Services/Analysis.cs L3-13`, `frontend/src/components/Results.tsx L127-158`.

- **Reproducción** Seguir el agregado de un quinto perfil desde DI hasta la exportación.
- **Evidencia actual** Report tiene cuatro propiedades y el despacho mezcla tipos, rótulos y filas ARCA en rows.
- **Impacto** Un cambio de nombre o contrato exige ediciones coordinadas.
- **Propuesta** Definir adaptadores con clave estable y diagnóstico común opcional.
- **Alternativa** Conservar propiedades y extraer solo el despacho.
- **Riesgo** Romper consumidores de rows.
- **Pruebas** Instantáneas HTTP y CSV de los cuatro perfiles.
- **Resultado esperado para aceptar** El despacho deja de depender de rótulos traducidos y los clientes actuales siguen leyendo los resultados.
- **Dependencias** ARC-001
- **Fuente** Implementación y pruebas del commit auditado

### CMP-003 · DGI coteja texto y posición sin distinguir cambio de representación

**Media · M · Uruguay · Comparación** · Confirmado mediante inspección de código · Abierto

**Ubicación** DgiComparator.Pair / Fields en `backend/Comparators/DgiComparator.cs L43-64`, `backend/Services/Uruguay/DgiXml.cs L5-21`.

- **Reproducción** Seguir dos ítems intercambiados y cambiar una representación 100 por 100.00.
- **Evidencia actual** La unión compara cadenas y empareja por índice. Las referencias múltiples no se resuelven como nota única.
- **Impacto** Diferencias de orden o escala pueden confundirse con cambios de importe.
- **Propuesta** Usar claves fiables y decimales tipados, conservar el valor literal.
- **Alternativa** Indicar cruce posicional y revisión.
- **Riesgo** Unificar artículos repetidos indebidamente.
- **Pruebas** Productos duplicados, permutados y referencias globales.
- **Resultado esperado para aceptar** La equivalencia decimal no elimina diferencias XML y la identidad dudosa queda explícita.
- **Dependencias** CMP-001
- **Fuente** Implementación y pruebas del commit auditado

## Fase 6E

### UI-001 · Una selección inválida deja disponible el archivo anterior

**Media · S · Todos · Interfaz** · Confirmado mediante reproducción · Resuelto en 6E

El reemplazo cancela la solicitud anterior y limpia la posición rechazada. Se conserva la otra posición al sustituir un solo XML.

**Ubicación** Tool.choose en `frontend/src/pages/Tool.tsx L36-51`, `frontend/src/pages/Tool.tsx L95-114`.

- **Reproducción** Seleccionar uy-factura.xml y sustituir por fallo.txt en el selector de archivos mediante Playwright.
- **Evidencia actual** Aparece la alerta, el nombre anterior permanece visible y Analizar sigue habilitado.
- **Impacto** Se puede procesar otro documento por error.
- **Propuesta** Invalidar el slot rechazado y exigir selección válida.
- **Alternativa** Solicitar confirmación visible para reutilizarlo.
- **Riesgo** Descartar el otro archivo válido del par.
- **Pruebas** Selector, arrastre y reemplazo de uno o dos ficheros.
- **Resultado esperado para aceptar** La acción queda bloqueada hasta resolver el rechazo.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

### UI-002 · Los filtros usan nombres internos y la búsqueda XML depende del placeholder

**Baja · S · Todos · Interfaz** · Confirmado mediante inspección de código · Resuelto en 6E

El analizador prioriza impedimentos. Los filtros y búsquedas tienen etiquetas en español y las búsquedas identifican cada XML.

**Ubicación** Diagnostics.render / Source en `frontend/src/components/ArcaDetails.tsx L225-247`, `frontend/src/components/Results.tsx L32-47`, `frontend/smoke.mjs L48-61`.

- **Reproducción** Inspeccionar el nombre accesible de los selectores y escribir una búsqueda.
- **Evidencia actual** aria-label usa level o category y el buscador pierde su texto visible al escribir.
- **Impacto** La navegación asistida pierde contexto en español.
- **Propuesta** Etiquetas persistentes con rol y documento.
- **Alternativa** aria-labelledby con texto oculto accesible.
- **Riesgo** Actualizar selectores de smoke.
- **Pruebas** Tabulador, lector y dos archivos.
- **Resultado esperado para aceptar** Todos los controles tienen nombre en español y se distinguen los dos XML.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

### PERF-001 · Mostrar cien filas no limita el trabajo previo

**Media · M · Todos · Rendimiento** · Confirmado mediante reproducción · Parcial en 6E

El analizador difiere el montaje técnico. La copia y el CSV se preparan bajo demanda. Queda pendiente medir latencia con lotes representativos antes de decidir sobre virtualización.

**Ubicación** Results.render / Comparator.Compare en `frontend/src/components/Results.tsx L13-56`, `frontend/src/components/Results.tsx L80-123`, `frontend/src/components/Results.tsx L150-210`, `backend/Comparators/Comparator.cs L7-43`.

- **Reproducción** Repetir la comparación de 150 líneas del informe de rendimiento.
- **Evidencia actual** 70 798 bytes de entrada producen 347 275 bytes JSON. Se crean detalles y mensajes completos antes de copiar.
- **Impacto** Más memoria y trabajo por actualización. La latencia visual no se midió.
- **Propuesta** Preparar copia bajo demanda, medir render y virtualizar XML si procede.
- **Alternativa** Mantener JSON y diferir paneles cerrados.
- **Riesgo** Perder contenido al exportar.
- **Pruebas** Comparar tiempo y tamaño con la misma serie y validar CSV íntegro.
- **Resultado esperado para aceptar** No se materializa el texto de copia hasta solicitarlo y el CSV conserva filas no visibles.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

## Fase 6F

### TEST-001 · Las pruebas de diagnóstico no siempre fijan contexto y gravedad

**Media · M · Todos · Pruebas** · Confirmado mediante inspección de código · Parcial en 6F

**Ubicación** UruguayTests.Finding / Context en `Tests/UruguayTests.cs L44-86`, `Tests/ParaguayTests.cs L182-187`, `Tests/ArgentinaTests.cs L39-44`.

- **Reproducción** Leer aserciones para E04 y las teorías por campo.
- **Evidencia actual** Regresiones por país y disposición, límite del CAE con fuente y ruta, y E04 separado de CAE. Quedan reglas históricas sin casos independientes. [Guía 6F](../remediation/phase-6f/README.md)
- **Impacto** Una guía semánticamente discutible pasa en verde.
- **Propuesta** Añadir oráculos independientes con versión, valor, ruta, gravedad y ausencia de diagnósticos incompatibles.
- **Alternativa** Pruebas de contrato por familia con casos dorados.
- **Riesgo** Fijar textos incidentales.
- **Pruebas** Pares positivo y negativo y fecha límite por regla.
- **Resultado esperado para aceptar** Un cambio de significado o asociación falla aunque coincidan el campo y el recuento.
- **Dependencias** FIS-UY-001
- **Fuente** Implementación y pruebas del commit auditado

### DOC-001 · El expediente DGI carece de cotejo binario oficial

**Baja · S · Uruguay · Fuentes** · Limitación conocida · Pendiente de validación

**Ubicación** DgiCatalog.Schema / Format en `docs/uruguay/official-sources.md L1-30`, `backend/Services/Uruguay/DgiCatalog.cs L4-6`.

- **Reproducción** Contrastar los enlaces del expediente con Documentos de interés de DGI.
- **Evidencia actual** El portal DGI devolvió HTTP 403. Sigue pendiente el cotejo binario del ZIP oficial. [Guía 6F](../remediation/phase-6f/README.md)
- **Impacto** No se acredita que esos bytes coincidan con producción.
- **Propuesta** Registrar descarga oficial, hash por miembro, edición y fecha.
- **Alternativa** Mantener aviso de procedencia secundaria.
- **Riesgo** Confundir metadatos del ZIP con cambios funcionales.
- **Pruebas** Comparación binaria y recompilación de esquemas aislada.
- **Resultado esperado para aceptar** Cada diferencia queda explicada por archivo o se conserva el estado pendiente.
- **Dependencias** ZIP oficial 1.44.2
- **Fuente** DGI Documentos de interés

### DEP-001 · Herramientas de desarrollo comparten el manifiesto de ejecución

**Baja · S · Todos · Dependencias** · Confirmado mediante inspección de código · Resuelto en 6F

**Ubicación** frontend.scripts.build en `frontend/package.json L13-29`.

- **Reproducción** Revisar dependencies y ejecutar npm outdated.
- **Evidencia actual** Herramientas en devDependencies, versiones bloqueadas sin cambios y compilación limpia con npm ci. [Guía 6F](../remediation/phase-6f/README.md)
- **Impacto** Una instalación omitiendo desarrollo arrastra herramientas. No implica exposición del bundle.
- **Propuesta** Clasificar dependencias por etapa y documentar la construcción reproducible.
- **Alternativa** Desplegar únicamente dist.
- **Riesgo** Omitir herramientas durante el build.
- **Pruebas** Instalación limpia, compilación y smoke.
- **Resultado esperado para aceptar** La entrega estática no necesita herramientas de prueba ni compilador.
- **Dependencias** Sin bloqueo identificado
- **Fuente** Implementación y pruebas del commit auditado

## Fase 7

### MAP-001 · Falta evidencia para unir XML con pantallas y registros

**Informativa · XL · Todos · Integración** · Limitación conocida · Pendiente de validación

**Ubicación** Issue.Path / DgiXml.PathOf en `backend/DTOs/Reports.cs L1-4`, `backend/Services/Uruguay/DgiXml.cs L4-17`.

- **Reproducción** Comparar dos Item hermanos y examinar los datos de diagnóstico.
- **Evidencia actual** La ruta DGI no lleva índices y la posición se guarda aparte. No hay identificador de equivalencia ni versión de pantalla.
- **Impacto** No puede inferirse una columna fiable desde el nombre local.
- **Propuesta** Registrar equivalencias versionadas, cardinalidad y evidencia.
- **Alternativa** Iniciar con diccionario documental sin conexiones.
- **Riesgo** Confundir posición con clave persistente.
- **Pruebas** Muestras anonimizadas trazadas en ambos sentidos.
- **Resultado esperado para aceptar** Ninguna relación se considera confirmada sin evidencia y alcance de versión.
- **Dependencias** ARC-002, Muestras anonimizadas y diccionario autorizado
- **Fuente** Implementación y pruebas del commit auditado

Las fases 8 a 11 son propuestas de producto sin defectos imputados. Ver la [hoja de ruta](implementation-roadmap.md).
