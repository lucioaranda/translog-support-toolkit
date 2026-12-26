# Piloto supervisado de soporte XML · Fase 6F

## Puesta en marcha

Con .NET SDK 10 según `global.json` y Node.js 22.12+ desde la raíz, ejecutar en dos terminales.

```sh
dotnet restore
dotnet run --project backend --urls http://localhost:5050
```

```sh
cd frontend
npm ci
npm run build
npm run dev
```

Instalar también las dependencias de desarrollo para compilar. El sitio estático resultante está en `frontend/dist`. La API se ejecuta por separado.

1. Abrir http://localhost:5173 y elegir **Analizar XML**. Empezar con `frontend/public/examples/uy-cambio.xml`. Usar únicamente archivos sintéticos o anonimizados en el piloto.
2. Revisar problema, acción y ruta XML. Usar la ubicación de Translog solo si está confirmada. Las referencias [7A](../../mapping/argentina/README.md) dependen de la ruta y del tipo. No se consultan bases de datos.
3. **Copiar impedimentos** y **Exportar impedimentos CSV** incluyen solo los bloqueos locales. Los avisos, controles sin verificar y exportaciones completas siguen en el detalle técnico. Revisar el contenido antes de compartirlo.
4. Probar `uy-rechazado.xml`. El acuse describe una respuesta previa. Regenerar y analizar el comprobante corregido por separado. Con análisis incompleto, conseguir el documento completo o contrastar la versión con el organismo. Ningún estado garantiza aceptación.

## Alcance y evidencia

La API añade `service`, `analysisIncomplete` y `issues[].disposition` a los informes de análisis y comparación. Conserva `kind` y `severity`. Se distingue entre impedimento local (`blocker`), rechazo informado (`rejection`), advertencia (`warning`), control pendiente (`unverified`) e información (`information`).

- **WSFEv1**. [Perfil local de ARCA](../phase-6b/source-verification.md) y [catálogo](../../../backend/Catalogs/Argentina/arca-errors.json). Cabecera y numeración según 10001, 10002, 10004, 10006, 10008 y 10010. Ausencia y valor fuera de rango se distinguen. Se reutilizan condiciones de IVA, asociaciones y tolerancias fiscales de 10023, 10029, 10048 y 10061. Se conservan los controles de moneda 10037 a 10039. La comparación oficial de 10119 requiere datos externos.
- **WSFEXv1**. Probar `arca-exportacion.xml`. Cobertura parcial de FEXAuthorize/Cmp y respuesta. Se verifican cardinalidad y formato de los campos numéricos obligatorios de ClsFEXRequest. Moneda_ctz es decimal opcional en la [copia WSDL](https://github.com/ramiidv/arca-sdks/blob/abf9a2efc8cc255d9c9bf818715f916a9b2e0a17/packages/facturacion/wsdl/wsfexv1.wsdl) con SHA-256 `2eaac072f54bb3aa026b1aeb3b9afc8ff88e3b28d01f48994056b01b60b0a775`. Esto no determina cuándo se exige fiscalmente. El [WSDL oficial](https://servicios1.afip.gov.ar/wsfexv1/service.asmx?WSDL) y el [portal ARCA](https://www.arca.gob.ar/ws/documentacion/ws-factura-electronica.asp) devolvieron HTTP 403. Quedan pendientes la vigencia y los límites de cotización. No se extrapolan reglas de WSFEv1 ni se comparan monedas internas.
- **SIFEN, SII y DGI**. Se reutilizan los perfiles DE 150, DTE y CFE, sus controles estructurales, identificación, referencias y requisitos condicionales. Los resultados de respuesta se muestran separados. No se acredita la autorización, el padrón, la confianza del certificado ni la identidad del remitente.

## Controles y pendientes

- TEST-001 parcial. Se fija la clasificación por país, campo y evidencia, el límite inclusivo del CAE según Formato CFE 25-2, el contexto de rechazos y la separación de exportaciones. Faltan casos independientes para cada regla histórica.
- DOC-001 pendiente. El [expediente DGI](../../uruguay/official-sources.md) mantiene la procedencia secundaria. El acceso al portal devolvió HTTP 403. Falta cotejar cada miembro del ZIP oficial.
- DEP-001 resuelto. Herramientas en devDependencies, sin cambiar versiones bloqueadas. Instalación limpia, compilación y navegador. npm audit y dotnet list package --vulnerable --include-transitive sin vulnerabilidades informadas por las fuentes consultadas.

## Medición local

API .NET 8 en Debug, localhost, durante la prueba de navegador. Mediana de cinco solicitudes multipart consecutivas por caso con curl tras descartar una de calentamiento. Tiempo total HTTP y tamaño del cuerpo recibido. No mide renderizado ni permite inferir una mejora frente a 6E.

| Operación | Ejemplos | Mediana | Bytes |
| --- | --- | ---: | ---: |
| analyze | arca-factura | 19,45 ms | 4410 |
| analyze | uy-sobre | 18,61 ms | 9042 |
| analyze | cl-factura | 15,15 ms | 5768 |
| compare | py-factura y py-credito | 38,92 ms | 46032 |

Para reproducir desde la raíz, repetir por ejemplo con cada archivo. Para comparar, usar la ruta `/api/xml/compare` y añadir el campo `compared` con el segundo XML.

```sh
curl -fsS -o /dev/null -w '%{time_total} %{size_download}\n' -F original=@frontend/public/examples/arca-factura.xml http://localhost:5050/api/xml/analyze
```
