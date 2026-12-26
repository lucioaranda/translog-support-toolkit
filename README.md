# Translog Support Toolkit

Primera versión de soporte para XML de facturación electrónica. Los diagnósticos orientan al operador. No acreditan validez tributaria, autorización ni firma.

## Diagnóstico operativo · Fase 6F

[Guía de piloto, controles y límites](docs/remediation/phase-6f/README.md). La API clasifica los impedimentos y separa los rechazos declarados en respuestas. Se pueden copiar o exportar solo los impedimentos. La cobertura de exportaciones WSFEXv1 es parcial.

Al analizar un comprobante, la primera vista agrupa impedimentos locales por comprobante, ruta, ítem y evidencia. La sección plegada reúne el informe completo, los avisos, la búsqueda XML, la copia y el CSV. Un acuse aislado o un país ambiguo no permiten decidir si el comprobante se puede transmitir. Cambiar de archivo invalida el resultado y cancela el análisis en curso. El comparador mantiene su vista de diferencias.

La clasificación utiliza los diagnósticos de 6D. Distingue los requisitos de formato de DGI y los campos exigidos por WSFEv1 de las recomendaciones orientativas. Las cotizaciones se revisan según las condiciones fiscales del XML. No se compara con monedas internas ni se infieren datos de Translog. Solo se muestran referencias verificadas del [diccionario 7A](docs/mapping/argentina/README.md) para la ruta y tipo aplicables. Las ubicaciones físicas siguen pendientes.

## Ejecución local

Instalar .NET 10 LTS con el SDK indicado en [global.json](global.json) (10.0.405 o parche posterior de la misma banda) y Node.js 22.12+ con npm. Desde la raíz, en una terminal:

```sh
dotnet restore
dotnet build
dotnet test
dotnet run --project backend --urls http://localhost:5050
```

En otra terminal:

```sh
cd frontend
npm ci
npm run build
npm run dev
```

Abrir http://localhost:5173 e ingresar a los casos de Inicio. Los archivos en frontend/public/examples son fragmentos ficticios simplificados, sin valor fiscal. Swagger UI está en http://localhost:5050/swagger. Con ambos servidores activos, ejecutar npm run smoke desde frontend. Usa Chromium local en /usr/bin/chromium o en la ruta indicada por CHROME. Ejecutar la prueba solo en un entorno aislado con los ejemplos, porque inicia Chromium sin sandbox.

## Publicación autocontenida de la API

Desde la raíz, con Node, curl y acceso a Microsoft y NuGet, ejecutar `node scripts/runtime.mjs linux-x64` o `node scripts/runtime.mjs win-x64`. El script comprueba la revisión estable y genera una carpeta nueva en `backend/bin/self-contained/<RID>/<runtime>`. Usar la carpeta completa, incluidos catálogos y esquemas. Desde allí ejecutar `./Api` o `./Api.exe` con `--urls http://localhost:5050`. No requiere instalar .NET por separado. El frontend se compila aparte. Para la edición instalable, ver [Windows x64, piloto y actualizaciones](docs/remediation/phase-6g/README.md).

El día 15 de cada mes [GitHub Actions](.github/workflows/runtime.yml) ejecuta `node scripts/runtime.mjs`. Ante una actualización de [Microsoft](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json), revisar el SDK fijado y Microsoft.AspNetCore.Mvc.Testing, aplicar los parches en una rama y repetir compilaciones, pruebas, formato, auditorías y smoke. Regenerar cada paquete y verificarlo en su plataforma antes de distribuirlo. Actualizar el runtime del equipo no parchea una copia autocontenida.

Cambios incompatibles consultados en [.NET 9](https://learn.microsoft.com/dotnet/core/compatibility/9.0), [.NET 10](https://learn.microsoft.com/dotnet/core/compatibility/10), [ASP.NET Core 9](https://learn.microsoft.com/aspnet/core/breaking-changes/9/overview) y [ASP.NET Core 10](https://learn.microsoft.com/aspnet/core/breaking-changes/10/overview). Se usa X509CertificateLoader para certificados, se rechaza Host ausente y se conservan los controles locales sin reenvío de encabezados. Verificar el contrato JSON y Swagger con la suite y las dependencias transitivas con `dotnet package list --vulnerable --include-transitive`.

## REST

Las operaciones usan multipart/form-data. La respuesta JSON de análisis incluye country, data, issues y xml depurado. Comparar devuelve original, compared y rows. Errores de entrada generan HTTP 400, y las peticiones demasiado grandes pueden devolver 413.

```sh
curl -F original=@frontend/public/examples/chile.xml http://localhost:5050/api/xml/analyze
curl -F original=@frontend/public/examples/factura.xml -F compared=@frontend/public/examples/nota.xml http://localhost:5050/api/xml/compare
```

Vite reenvía /api a http://localhost:5050. Usar únicamente en un equipo de confianza, sin túneles, publicación de puertos ni proxies externos. No hay autenticación. No ingresar datos reales en búsquedas. Ver [ejecución segura](docs/security/local-deployment.md) y [controles y límites](docs/security/README.md). No hay MySQL ni conexión a servicios fiscales.

## Alcance de los diagnósticos

- Estructura general. Se revisan la sintaxis, las hojas vacías y la disponibilidad de tipo, fecha y total en perfiles conocidos. Las advertencias de disponibilidad no implican obligatoriedad legal. El país se infiere por nombres locales, incluso en sobres SOAP. El resumen muestra el primer valor encontrado por categoría, sin consolidar lotes. El XML depurado permite consultar el resto.
- Argentina, ARCA. Los resultados de cada comprobante se presentan por separado. El resumen de compatibilidad usa únicamente el primer detalle. Ver la sección WSFEv1.
- Paraguay, SIFEN. Usar [la guía del analizador v150](docs/paraguay/README.md). La comparación admite factura y nota en ambos órdenes. Solo se atribuye una respuesta a un documento con CDC inequívoco.
- Chile, SII. Ver la [guía de DTE](docs/chile/README.md), la [matriz local](docs/chile/coverage.md) y los [32 casos ficticios](docs/chile/examples.md). Desde Analizar XML se puede consultar el catálogo sin archivos con `GET /api/sii/errors?q=RSC`. El informe incorpora `sii.documents`, `sii.results` y filas de comparación fiscal. Los estados de envío, intercambio y aceptación comercial se presentan por separado.
- Uruguay, DGI. [Guía CFE](docs/uruguay/README.md), [matriz de cobertura](docs/uruguay/coverage.md), [ejemplos](docs/uruguay/examples.md) y [fuentes](docs/uruguay/official-sources.md). Desde Analizar XML, consultar códigos de DGI sin subir archivos. Probar `GET /api/dgi/errors?q=E04`. La API devuelve `dgi.documents`, `dgi.results` y filas de comparación `fiscal`. Inicio incluye una nota parcial, un acuse mixto y diferencias de RUT, CAE e IVA. Se comprueban localmente los esquemas disponibles y firmas de raíz compatibles antes del ocultamiento. La vigencia normativa de las copias consultadas requiere confirmación.
- La comparación usa rutas de elementos, atributos y valores con extremos recortados. Conserva la URI de cada namespace con alias internos y descarta prefijos, comentarios e indentación. Agrupa hermanos de igual nombre por posición. En ARCA alinea FECAEDetRequest, FECAEDetResponse y ResultGet por número y repetición dentro del lote. Conviene comparar el mismo punto de venta y tipo. Las diferencias de envoltorio o de estructura entre solicitud y respuesta pueden ser esperables. El contenido mixto se compara por texto directo concatenado. El filtro de diferencias incluye campos vacíos. La tabla muestra bloques de 100 y el CSV incluye todas las filas.

## Paraguay · SIFEN y e-Kuatia

En **Analizar XML** abrir **Consultar códigos de SIFEN** y buscar `2441` o `dCdCDERef`. El catálogo local conserva 570 entradas para 509 códigos, incluidas revisiones y reglas históricas. En Inicio se pueden probar la comparación de receptores, una nota parcial, el IVA por ítem y un lote mixto. Los archivos de demostración están sin firmar.

```sh
curl "http://localhost:5050/api/sifen/errors?q=2441"
curl -F original=@frontend/public/examples/py-iva.xml http://localhost:5050/api/xml/analyze
curl -F original=@frontend/public/examples/py-parcial.xml -F compared=@frontend/public/examples/py-factura.xml http://localhost:5050/api/xml/compare
```

La API agrega `sifen.documents`, `sifen.results` y la comparación `fiscal`. Siguen disponibles la comparación estructural `rows` y el XML depurado. La [matriz de cobertura](docs/paraguay/coverage.md) separa las reglas verificables localmente de las que necesitan servicios o antecedentes. Ver [fuentes y versiones](docs/paraguay/official-sources.md).

## Argentina · WSFEv1

Desde Analizador XML, abrir **Consultar códigos de ARCA** sin seleccionar un archivo. Buscar por código, campo, categoría o palabras sin distinguir acentos. El endpoint de Swagger `GET /api/arca/errors?q=10243` devuelve las entradas coincidentes, su orientación y fuente. Sin q devuelve el catálogo completo. La API mantiene los dos POST y amplía issues con campos opcionales y el informe con arca.vouchers y arca.results.

Inicio incorpora tres escenarios sintéticos.

- Lote parcial. Revisar Resultado P, los detalles A y R, CAE, vencimiento, observaciones y evento desconocido.
- Factura y nota de crédito parcial. Invertir el orden con los archivos arca-factura.xml y arca-nota.xml. Las diferencias de importe se señalan para revisión manual.
- Nota MiPyME con inconsistencias. Filtrar por gravedad, número o categoría. Revisar IVA, asociación, fecha y CUIT. El CSV y la copia incluyen todos los diagnósticos, incluso los filtrados.

Los controles de IVA, documentos asociados e importes están vinculados al manual WSFEv1 v4.8. Los mensajes del XML conservan su nivel y texto depurado. Verde indica comprobaciones locales. Consultar [fuentes oficiales, fechas, tolerancias, límites y actualización del catálogo](docs/argentina/official-sources.md) para las 496 claves distintas, 42 referencias de validación y sus excepciones. Los cuatro JSON en backend/Catalogs/Argentina separan entradas y guías, tipos, condiciones IVA y asociaciones. Tras editarlos según la documentación, volver a compilar, probar y reiniciar la API.

## Seguridad

El modo Local es el único admitido. Un 403 indica acceso rechazado y un 429 indica que hay que esperar a que finalice otro análisis. En Uruguay, revisar `dgi.signatures` por documento. La integridad local no certifica confianza, revocación ni autorización. Ver [estados y perfiles](docs/security/signature-validation.md).

Se admiten .xml de hasta 2 MiB por archivo, 4 300 000 bytes por petición, 12 000 elementos y atributos en conjunto y 48 niveles bajo la raíz. Los campos escalares identificativos y de importes de cada detalle ARCA tienen un límite técnico de 128 caracteres. Se neutralizan prefijos de fórmula en CSV. El lector prohíbe DTD, no tiene resolutor externo y omite instrucciones de procesamiento. Se procesan archivos en memoria sin persistirlos. Nunca se reescribe el original. La representación formateada pierde firmas, comentarios y otros secretos reconocidos. En Chile se revisan XSD, XMLDSig y TED antes del ocultamiento. En SIFEN, XSD, firma y QR se comprueban en memoria antes de ocultar campos sensibles. Los demás diagnósticos y la comparación usan la representación depurada. Los valores ocultos no se pueden comparar. Revisar campos personalizados y texto libre antes de compartir informes, que aún pueden contener datos fiscales y personales. No registrar cuerpos HTTP. El navegador guarda la preferencia de tema. Los CSV descargados y el portapapeles quedan bajo control del operador.

## Arquitectura

backend contiene Controllers para HTTP, DTOs de transporte, Models para documentos, Services para orquestación, Validators para lectura y aritmética y Comparators para diferencias. Cada CountryAnalyzer implementa ICountryAnalyzer mediante Profile y se registra en Program.cs. Tests combina xUnit con WebApplicationFactory. frontend/src organiza páginas, componentes, hooks, interfaces y servicios REST. React y TypeScript se compilan con Vite y Tailwind CSS. Los demás módulos del menú permanecen deshabilitados. Las banderas proceden de flag-icons y su licencia se incluye en public.

## Exactitud fiscal · Fase 6B

Consultar el [seguimiento y las pruebas](docs/remediation/phase-6b/README.md). Los ocho archivos `fase6b-*.xml` de frontend/public/examples son sintéticos, con errores intencionales y sin valor tributario. Comparar repetido con intercambio y arca-factura con fase6b-nota. La identificación ambigua deja solo la comparación estructural. En respuestas DGI confirmar edición y remitente antes de corregir un documento. E04 en Mensajes v19 corresponde a firma y E03 a tipo o número frente al CAE.
