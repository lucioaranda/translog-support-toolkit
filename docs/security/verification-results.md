# Verificación de Fase 6A

Rama `feature/phase-6a-security-hardening`, [base y cambios](README.md). Medición con SDK 8.0.428 y el paquete Api del informe Cobertura, sin mezclar el ensamblado de pruebas.

| Indicador | main d70aee6 | 7448c61 |
|---|---:|---:|
| Aprobadas / total | 363 / 363 | 392 / 392 |
| Fallidas / omitidas | 0 / 0 | 0 / 0 |
| Líneas | 91,85 % | 92,16 % |
| Ramas | 79,05 % | 79,34 % |

29 casos adicionales. Integración de registro en dos entornos, excepción simulada, red, cancelación y certificados efímeros. Se ejercitaron firmas correctas, alteraciones de contenido, digest y firma, fechas, certificado ausente o ilegible, algoritmos desconocidos, referencias externas y ambiguas, duplicados, sobre, CFE y reporte. Se conservaron los casos de Argentina, Chile y Paraguay. Sin cambios en dependencias, 104 XML de ejemplo, 28 XSD ni auditoría.

## Reproducción

Desde la raíz, repetir la cobertura en cada revisión con directorios de salida separados.

```sh
dotnet restore
dotnet build
dotnet test
dotnet format whitespace --no-restore --verify-no-changes
dotnet list package --vulnerable --include-transitive
dotnet test --no-build --collect:"Code Coverage;Format=Cobertura" --results-directory /tmp/cc6
cd frontend
npm ci
npm run build
npx prettier --check src smoke.mjs
npm audit
```

Todo finalizó correctamente. Compilación .NET con cero errores y advertencias. VSTest advirtió sobre el directorio temporal de artefactos. Se obtuvo el XML de cobertura. Avisos de instalación de esbuild y directivas use client de lucide-react sin impedir la compilación. NuGet con transitivas y npm informaron cero vulnerabilidades conocidas en la consulta.

Con [ambos servicios iniciados](local-deployment.md), esperar respuesta de /swagger/v1/swagger.json y ejecutar `npm run smoke` en frontend. Chromium pasó Inicio, análisis, comparación, cuatro catálogos, aviso de seguridad, detalle DGI, modo oscuro, 375 px, CSV y copiado vía Vite. Primer intento anticipado con API no disponible. Repetición correcta con API lista. Usar solo ejemplos en entorno aislado por el navegador sin sandbox.

## HTTP real y controles manuales

1. Arrancar desde backend con `ASPNETCORE_ENVIRONMENT=Development dotnet bin/Debug/net8.0/Api.dll` y repetir en Production. Capturar localmente ambas consolas, incluida Vite. Con ss se observaron 127.0.0.1 y [::1] en 5050 y [::1] en 5173. Swagger JSON directo respondió 200 por IPv4 e IPv6.
2. En los puertos 5050 y 5173 consultar /api/{arca,sifen,sii,dgi}/errors con códigos conocidos y un UUID aleatorio en q y Authorization. Se obtuvo 200 con resultados y lista vacía respectivamente, y 400 con cuatro repeticiones del UUID. Subir XML sintético con el UUID en Token y nombre de archivo a analyze y compare. Se obtuvo 200 con ocultamiento y 400 con XML roto. Buscar el marcador literal en ambas capturas. Cero coincidencias en ambos entornos.
3. Host u Origin externo y Sec-Fetch-Site cross-site por separado recibieron 403. Se rechazaron arranques con --urls en 192.0.2.1, Security:Mode Shared, Kestrel:Endpoints alternativo, HTTP_PORTS y --host externo de Vite. No se usó una segunda máquina ni se lanzó un IDE.
4. Mantener cuatro cargas multipart locales incompletas sobre la API en este equipo. Una adicional recibió 429. Tras cerrar las conexiones se recuperó el 200. Ajustar la cantidad al [límite del equipo](xml-security.md). No se midió resistencia a agotamiento prolongado.

Sin validación con documentos reales, autoridades fiscales ni servicios externos de certificados. El resultado de los escáneres depende de los avisos publicados a la fecha.
