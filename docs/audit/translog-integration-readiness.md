# Preparación de las equivalencias y los diagnósticos

## Decisión

El sistema ya aporta evidencia XML y diagnósticos para iniciar un diccionario revisable. La automatización de cruces con registros empresariales depende de artefactos aún no proporcionados (MAP-001). No se dedujeron tablas, columnas ni campos visibles de Translog. No se abrió ninguna conexión de datos.

## Unidad conceptual de equivalencia

|Dimensión|Contenido mínimo|Regla de control|
|---|---|---|
|Alcance|País, organismo, servicio, tipo, versión XML, versión de aplicación y período|Una equivalencia solo se aplica dentro de todas sus condiciones.|
|Identidad|Emisor, tipo, serie o punto, número, CDC cuando proceda, identidad de línea y contexto de lote|Distinguir clave de negocio de posición. Cero o varias coincidencias requieren decisión explícita.|
|Origen XML|Ruta con URI, repetición, atributo o texto, línea y posición, valor literal depurado, tipo, escala, unidad y moneda|Distinguir ausente, vacío, cero, oculto e ilegible. No persistir XML para probar una relación.|
|Pantalla|Referencia a captura desidentificada, versión, sección y etiqueta comprobada|No inferir almacenamiento a partir de la etiqueta.|
|Origen relacional|Identificadores autorizados de tabla y columna, clave, cardinalidad, sentido, condiciones y versión de esquema|Registrar cada salto y su evidencia. Prohibir inferencia de joins por similitud de nombres.|
|Transformación|Entradas, operación, salida, precisión, redondeo, tolerancia, tratamiento de nulos y reversibilidad|Distinguir una aproximación de una igualdad exacta.|
|Evidencia|Referencia a caso anonimizado, fecha, revisor, fuente, contraejemplo y estado|Propuesta, observada, confirmada, contradicha o retirada. Mantener historial sin sustituir silenciosamente la versión anterior.|

Una equivalencia directa conserva el dato. Una calculada requiere fórmula y operandos, por ejemplo una suma de impuestos. Una concatenada identifica segmentos y relleno, como el CDC. Una transformada conserva la representación y normalización de fecha. Una condicional selecciona una rama por tipo. Una relacional recorre una o varias asociaciones verificadas. Una constante requiere evidencia de invariancia en su alcance. Una automática registra el evento generador y puede carecer de origen persistido. Son clases de relación posibles, sin afirmar que Translog las implemente.

Recolectar primero XML y pantalla del mismo comprobante, datos anonimizados, relaciones declaradas y versión. Contrastar una segunda operación que cambie el valor, otra con ausencia y una con línea repetida. Confirmar por revisión humana y conservar contraejemplos. Si la aplicación calcula un campo, comparar primero sus entradas. Sin identidad inequívoca no asignar causa a una columna.

## Contrato común incremental

Issue ya expresa nivel, mensaje, categoría, número, campo, ruta, actual, esperado, código, descripción, causa, recomendación, fuente, origen, CDC e ítem. Row usa cadenas y Report añade cuatro secciones opcionales. AR usa Correcto y origen textual, PY lleva CDC y omisiones, CL inserta línea en Origin, UY agrupa casi todos los controles locales como advertencias. No basta con convertir niveles.

Proponer un registro por comprobación con los grupos siguientes.

1. Identificador interno estable de regla y de ocurrencia, país, organismo, operación, tipo de comprobante, versión, identidad fiscal y documento de origen.
2. Categoría, gravedad para soporte, certeza, alcance local o externo, estado de verificación y motivo de omisión. Separar código oficial, ámbito, mensaje original depurado, descripción oficial y glosa local.
3. Campo, ruta expandida, línea, posición, producto y criterio de correspondencia. Valor encontrado y esperado tipados, representación literal, diferencia con signo, fórmula, operandos, escala, tolerancia, moneda y redondeo.
4. Causa posible, recomendación, fuente identificable con sección, intervalo de vigencia, edición comprobada y vínculo opcional a una equivalencia revisada.

|Estado|Evidencia necesaria|
|---|---|
|Error estructural confirmado|Incumplimiento del esquema aplicable identificado|
|Inconsistencia aritmética confirmada|Operandos completos, fórmula y margen aplicables|
|Incompatibilidad fiscal respaldada|Regla documentada, excepciones resueltas y fecha conocida|
|Advertencia|Riesgo concreto que admite excepción|
|Orientación|Supuesto o fuente secundaria explícitos|
|Validación no realizada|Falta de datos, perfil o servicio|
|Indeterminado|Fuentes contradictorias o varias identidades|
|Estado oficial informado|Mensaje atribuido en XML, indicando por separado si se autenticó|

Primero fijar instantáneas de los seis endpoints y del CSV. Añadir información opcional junto a issues, rows, fiscal y secciones actuales, conservando serialización y Swagger. Implementar posteriormente un adaptador por país y pruebas de paridad, con lectura antigua en la SPA cuando falte el bloque nuevo. Versionar el contrato antes de retirar campos. Validar null, ausencia y clientes de tipo estricto.

## Fase de lectura de datos

Generar solo plantillas SELECT revisadas, con identificadores elegidos de un catálogo permitido y valores parametrizados con tipos explícitos. Nunca aceptar identificadores o fragmentos SQL del XML. Credencial de lectura mínima fuera de los informes, preferencia por réplica, aislamiento de empresa, límite de filas y tiempo, cancelación y trazas sin valores. Recuperar solo campos autorizados y comprobar cardinalidad antes de comparar. Cero filas es falta de evidencia. Varias filas son ambigüedad salvo relación múltiple documentada. La comparación debe reproducirse sin escrituras ni sugerir cambios automáticos.
