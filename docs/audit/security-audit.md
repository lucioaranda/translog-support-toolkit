# Seguridad, privacidad y confianza

## Alcance defensivo

Revisión estática, tests de integración existentes y entradas locales pequeñas. Se usaron únicamente ejemplos sintéticos. Sin explotación, enumeración de servicios externos, datos de clientes ni ensayos de agotamiento. Las prioridades de mitigación se recogen en SEC-001 a SEC-003, ARC-001 y PERF-001.

## Admisión y límites

|Tramo|Control observado|Límite de la garantía|
|---|---|---|
|XmlController y SafeXml.Load|POST multipart con original y, en compare, compared. 4 300 000 bytes por petición, extensión .xml, 1 a 2 097 152 bytes por archivo. Lee el contenido con XmlReader.|MIME del fichero no decide validez. Entrada inválida controlada devuelve 400. El servidor puede devolver 413 antes del controlador. Solo InvalidDataException tiene traducción local explícita.|
|XML exterior|DTD prohibida, XmlResolver nulo, 2 097 152 caracteres, sin comentarios ni instrucciones. No hay carga de entidades o esquemas de usuario.|Se materializa XElement antes de verificar profundidad y cantidad. El tope global de texto no es un límite individual por hoja.|
|Respuestas embebidas|getEstUpReturn y getEstDteReturn exigen RESPUESTA. xmlData de DGI se abre solo en su namespace. Ambos lectores prohíben DTD y resolución, con el mismo límite de caracteres.|Se rechaza reanidación específica. La verificación previa de nombres de atributos y URI no se repite simétricamente en el bloque chileno. Preservar los mismos controles después de expandir.|
|Árbol resultante|Hasta 12 000 elementos más atributos y 48 ancestros. Nombres de elemento hasta 128 y declaraciones externas de namespace hasta 512 caracteres.|Los nombres locales de perfiles tolerantes no acreditan origen. La selección por marcadores compite con namespaces fuertes.|
|Lotes|PY limita a 100 DE y 100 rDE, 1000 marcadores de respuesta y hojas DE a 4096. CL hasta 100 DTE, DD y SetDTE, identificadores seleccionados hasta 512. AR escalares seleccionados hasta 128.|AR y UY dependen del límite global para el volumen de comprobantes. El máximo XSD 250 de EnvioCFE es estructural. DgiXml.Read omite hojas mayores de 512. No confundir estos topes con límites legales.|
|XSD|Conjuntos locales con resolver nulo, dependencias resueltas desde Schemas. DGI ignora DTD en el lector de esquema empaquetado, restringe el nombre de importación y desactiva flags dinámicos.|El empaquetado es parte de la confianza. Verificar manifiestos antes de actualizar. El máximo de mensajes no limita todo el trabajo del validador.|

En comprobación directa, una DTD vacía dio 400. Un árbol de 49 elementos encadenados dio 200 y uno de 50 dio 400. XmlTests.Invalid y UruguayTests.SoapXmlData cubren rechazos exterior e interior. Ninguna de estas comprobaciones demuestra resistencia a carga concurrente. Conservar límites al incorporar lectura progresiva, cancelación, cuotas de salida y presupuestos por petición.

## Qué acredita una firma

SafeXml invoca DgiSecurity, SiiSecurity y, para rDE, SifenEnvelope antes del enmascaramiento general. La comprobación de firma compatible relee el archivo original preservando espacios. El esquema trabaja sobre el árbol cargado. El XML mostrado se vuelve a serializar y no sirve para verificar una firma. DgiSecurity oculta el QR tras su inspección. No persistir ni sobrescribir el original.

|Perfil|Cobertura e integridad local|Lo que queda abierto|
|---|---|---|
|ARCA|WSFEv1 utiliza credenciales de servicio, con Auth depurado. No exigir XMLDSig en cada detalle.|No se verifica sesión, CAE ni autorización contra ARCA.|
|SIFEN|rDE único por envoltorio, destino DE por Id único, referencia interna, transformaciones enveloped y C14N exclusiva, SignedInfo C14N, RSA y digest SHA-256. Certificado DER único comprobado, CheckSignature con certificado incluido. Fecha declarada en Asunción.|Sin cadena, revocación, titularidad ni autorización. QR limita host, rutas y parámetros, contrasta identidad, montos, fecha, cantidad y digest. No calcula hash con CSC ni prueba que el código impreso sea auténtico.|
|SII|Documento, Liquidacion, Exportaciones o SetDTE según contenedor. Bloquea ID duplicado, firma o destino ambiguo. Referencia única, C14N, RSA-SHA1 y SHA1 de perfil histórico. Vigencia declarada en Santiago con control de horas ambiguas.|SHA-1 es legado. Mantener compatibilidad aislada, sin extrapolar a nuevos perfiles. FRMT comprueba DD identificable en codificación soportada con clave RSA del CAF. FRMA solo se reconoce estructuralmente. La clave declarada no prueba procedencia del CAF.|
|DGI|Firma directa de raíz, URI vacía, transformación enveloped y canonicalización admitida, una Signature en la segunda lectura. CheckSignature verifica firma y referencias con certificado incluido. Vigencia evaluada al analizar.|Firmas múltiples o anidadas sin verificar. Falta distinguir perfil, algoritmo admitido por DGI y resultado del proveedor .NET. Vigencia actual no equivale a vigencia al emitir. QR contrasta identidad e importe, omite fecha y hash.|

Las restricciones de referencia, resolución local, unicidad y coincidencia de destino reducen el riesgo de confusión de nodos firmados. No se certifica inmunidad a sustitución de nodos. Los tres perfiles rechazan Object y RetrievalMethod en sus comprobaciones respectivas. Exigir coincidencia explícita entre identidad fiscal, nodo consumido y nodo verificado en futuras regresiones. Una firma presente, una estructura admitida, un DigestValue y SignatureValue coherentes, un certificado confiable, la titularidad, la vigencia, la revocación y la autorización son conclusiones distintas. Leer “integridad verificada” junto al alcance incluso en exportaciones.

## Datos y red

- Program configura buffer de formulario de 5 000 000 bytes, superior al límite de las cargas XML. No se encontró escritura deliberada de documentos, persistencia de incidentes, telemetría propia ni cliente fiscal en el flujo. No se auditó swap, volcado del proceso, extensiones del navegador ni proxies ajenos.
- SafeXml centraliza expresiones sobre nombres, atributos y texto, oculta Auth excepto Cuit escalar y preserva ciertas fechas de firma. No anonimiza nombres, domicilios, identificadores, importes ni texto libre. La coincidencia por subcadena también ocultó el campo ficticio Asignatura por contener sign. Una máscara no acredita igualdad. Nunca incluir originales en reportes compartidos.
- Los 400 por sintaxis indican posición y evitan el texto bruto. El detalle XSD se reduce a información estructural. No se observó registro de cuerpos en la ejecución. Sí se registró la consulta GET (SEC-001). No pegar datos personales en el buscador. Los enlaces de fuente se abren por acción del usuario con noreferrer. Frontend usa fetch relativo para API y ejemplos, fuentes locales y localStorage para tema.
- ResponseCache NoStore en operaciones XML. El estado React, el portapapeles y el CSV contienen información fiscal. CSV escapa delimitadores, comillas y prefijos de fórmula, incluso tras controles. Smoke probó fórmula y marcador sintético. No se certifica el comportamiento de todos los importadores. React renderiza texto escapado sin inyección explícita de HTML en los paneles revisados.
- Historial local de diez commits examinado por rutas y patrones de claves privadas y tokens comunes con git log -G. Sin coincidencias de esos patrones ni secretos reales identificados en la revisión. El muestreo no acredita ausencia universal. No se consultaron secretos externos.
- Swagger respondió en Production. Sin CORS permisivo registrado. El mismo origen no sustituye controles de acceso. Uso actual en loopback privado. Para red, exigir TLS, identidad, autorización por operación, control de origen, cuotas, logs depurados, errores uniformes, revisión de retención y restricción de Swagger. No publicar Vite como servidor de producción.

Al 21/12/2026 según el entorno, NuGet incluidos transitivos y npm audit no notificaron vulnerabilidades conocidas. Esto no cubre todo el runtime, sistema, Chromium ni avisos posteriores. No se demostró explotación contextual. Las versiones mayores disponibles y la advertencia de instalación de esbuild se separan del resultado de seguridad.
