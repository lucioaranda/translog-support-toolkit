# Translog Support Toolkit

Primera versión de soporte para XML de facturación electrónica. Los diagnósticos orientan al operador. No acreditan validez tributaria, autorización ni firma.

## Ejecución local

Instalar .NET SDK 8.0.1xx o posterior de la rama 8 y Node.js 22.12+ con npm. Desde la raíz, en una terminal:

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

Abrir http://localhost:5173 e ingresar a uno de los cuatro casos de Inicio. Los seis archivos en frontend/public/examples son fragmentos ficticios simplificados, sin valor fiscal. Swagger UI está en http://localhost:5050/swagger. Con ambos servidores activos, ejecutar npm run smoke desde frontend. Usa Chromium local en /usr/bin/chromium o en la ruta indicada por CHROME. Ejecutar la prueba solo en un entorno aislado con los ejemplos, porque inicia Chromium sin sandbox.

## REST

Las operaciones usan multipart/form-data. La respuesta JSON de análisis incluye country, data, issues y xml depurado. Comparar devuelve original, compared y rows. Errores de entrada generan HTTP 400, y las peticiones demasiado grandes pueden devolver 413.

```sh
curl -F original=@frontend/public/examples/chile.xml http://localhost:5050/api/xml/analyze
curl -F original=@frontend/public/examples/factura.xml -F compared=@frontend/public/examples/nota.xml http://localhost:5050/api/xml/compare
```

Vite reenvía /api al backend. Para servir dist de forma independiente, configurar un proxy de mismo origen para /api. Esta etapa carece de autenticación. Usar en un entorno privado y restringir el acceso antes de cualquier despliegue. No hay MySQL ni conexión a servicios fiscales.

## Alcance de los diagnósticos

- Estructura general. Se revisan la sintaxis, las hojas vacías y la disponibilidad de tipo, fecha y total en perfiles conocidos. Las advertencias de disponibilidad no implican obligatoriedad legal. El país se infiere por nombres locales, incluso en sobres SOAP. El resumen muestra el primer valor encontrado por categoría, sin consolidar lotes. El XML depurado permite consultar el resto.
- Argentina, ARCA. En cada FECAEDetRequest se señala CondicionIVAReceptorId ausente o vacío, con CbteDesde o posición. La respuesta puede omitir ese dato. El ejemplo usa el valor 6 solo como referencia. Se contrasta ImpTotal con ImpNeto + ImpIVA + ImpTrib + ImpOpEx + ImpTotConc.
- Paraguay, SIFEN. En gTotSub se contrasta dTotOpe con dSubExe + dSubExo + dSub5 + dSub10. Para comparar, colocar la factura primero. Se revisa la presencia de su DE/@Id entre los dCdCDERef de la nota. Una diferencia en dNumIDRec sugiere revisar el posible error 2441 según el caso aportado. No se consulta ni confirma el código ante SIFEN.
- Chile, SII. En Totales simples se compara MntTotal con MntNeto + IVA y MntExe si figura. Se omite la comprobación si aparecen conceptos adicionales desconocidos.
- Uruguay, DGI. En Totales se contrasta MntPagar con MntTotal + MontoNF.
- Las sumas son comprobaciones aritméticas orientativas. Se requieren todos los operandos de cada suma, se usa decimal con punto y comparación exacta. No se calculan tasas ni se aplican reglas de redondeo, XSD, padrones o catálogos oficiales. Revisar diferencias por redondeo y conceptos especiales.
- La comparación usa rutas de elementos, atributos y valores con extremos recortados. Conserva la URI de cada namespace con alias internos y descarta prefijos, comentarios e indentación. Agrupa hermanos de igual nombre por posición. En ARCA alinea FECAEDetRequest, FECAEDetResponse y ResultGet por número y repetición dentro del lote. Conviene comparar el mismo punto de venta y tipo. Las diferencias de envoltorio o de estructura entre solicitud y respuesta pueden ser esperables. El contenido mixto se compara por texto directo concatenado. El filtro de diferencias incluye campos vacíos. La tabla muestra bloques de 100 y el CSV incluye todas las filas.

## Seguridad

Se admiten .xml de hasta 2 MiB por archivo, 4 300 000 bytes por petición, 12 000 elementos y atributos en conjunto y 48 niveles bajo la raíz. El lector prohíbe DTD, no tiene resolutor externo y omite instrucciones de procesamiento. Se procesan archivos en memoria sin persistirlos. Nunca se reescribe el original. La representación formateada pierde firmas, comentarios y otros secretos reconocidos. Los campos sensibles se ocultan por nombre antes del análisis y la comparación. Los valores ocultos no se pueden comparar. Revisar campos personalizados y texto libre antes de compartir informes, que aún pueden contener datos fiscales y personales. No registrar cuerpos HTTP. El navegador guarda la preferencia de tema. Los CSV descargados y el portapapeles quedan bajo control del operador.

## Arquitectura

backend contiene Controllers para HTTP, DTOs de transporte, Models para documentos, Services para orquestación, Validators para lectura y aritmética y Comparators para diferencias. Cada CountryAnalyzer implementa ICountryAnalyzer mediante Profile y se registra en Program.cs. Tests combina xUnit con WebApplicationFactory. frontend/src organiza páginas, componentes, hooks, interfaces y servicios REST. React y TypeScript se compilan con Vite y Tailwind CSS. Los demás módulos del menú permanecen deshabilitados. Las banderas proceden de flag-icons y su licencia se incluye en public.
