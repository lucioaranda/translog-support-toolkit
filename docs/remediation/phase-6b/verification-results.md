# Evidencia de verificación

Linux x64, .NET SDK 8.0.428, Node 24.22.3 y Chromium local. Se inspeccionaron AGENTS.md, historial de los PR 1–6, auditoría, seguridad y perfiles nacionales. La rama se creó desde origin/main 75d91af con árbol limpio. Se reprodujeron los defectos con HTTP y se verificó su causa en código. Los casos nuevos se ejecutaron también en un worktree de la base con los ejemplos necesarios.

| Indicador | Base 75d91af | Final 0d5f60e |
|---|---:|---:|
| Pruebas aprobadas | 392 | 437 |
| Fallidas / omitidas | 0 / 0 | 0 / 0 |
| Líneas Api | 92,16 % | 92,68 % |
| Ramas Api | 79,34 % | 79,85 % |
| XML sintéticos / XSD | 104 / 28 | 112 / 28 |

Cobertura base del informe Cobertura de 6A, con árbol idéntico al merge, y medición final del paquete Api sin Tests. De la primera tanda de 33 pruebas nuevas, 31 fallaron en la base y dos eran controles positivos. Se añadieron luego 12 casos. En la revisión intermedia, la mayor exigencia de las pruebas identificó la falta de ruta y fuente en dos advertencias uruguayas, la ausencia de moneda en la muestra de IVA argentina y un evento genérico que perdía su nivel. Se agregaron las referencias, se aisló la muestra de IVA con moneda válida y se retuvo el evento sin inferir un país.

## Comandos y resultados

Todos los comandos finales terminaron en 0. Desde la raíz se ejecutaron:

```sh
dotnet restore
dotnet build
dotnet test
dotnet format whitespace --no-restore --verify-no-changes
dotnet list package --vulnerable --include-transitive
dotnet test --no-build --collect:"Code Coverage;Format=Cobertura" --results-directory /tmp/ccb
git diff --check
```

Compilación con cero advertencias y errores. NuGet no notificó vulnerabilidades. VSTest advirtió que no pudo guardar artefactos de sesión en /run/user/1000. Se leyó el archivo XML generado en el directorio explícito. Para repetir las regresiones en una copia de la base, copiar los ejemplos y FiscalRegressionTests.cs y ejecutar `dotnet test --filter FullyQualifiedName~FiscalRegressionTests`. Los 31 fallos corresponden a la primera tanda, no a todos los casos del archivo final.

Desde frontend:

```sh
npm ci
npm run build
npx prettier --check src smoke.mjs
npm audit
npm run smoke
```

Sin vulnerabilidades notificadas en npm. Avisos sobre scripts de instalación de esbuild y directivas use client de lucide-react. Para smoke arrancar primero ambos servicios según el [README](../../../README.md). Usar Chromium aislado solo con ejemplos. Se comprobaron las cuatro jurisdicciones, navegación, catálogos, identificación ambigua, cotización, distrito, bases, líneas repetidas, nota incompatible, firmas, CSV, portapapeles, tema oscuro y móvil. El ensayo de navegador verifica texto visible. Las aserciones sobre la semántica fiscal están en las pruebas de backend.

En una copia temporal de la compilación se invirtió entries de sifen-errors.json y se inició la API. Por HTTP con rProtDe y 1321, 2024-01-01 devolvió NT 21, 2025-02-01 devolvió NT 24 y una fecha no interpretable no dio fuente. En la configuración normal se repitieron las comprobaciones de 6A de HTTP local directo y Vite, IPv4/IPv6 de la API, rechazos de Host y Origin, cargas, errores, concurrencia 429, desconexión, recuperación y ausencia de marcadores en registros. No se contactaron servicios fiscales en tiempo de ejecución.

## Rendimiento en loopback

Dos procesos Debug consecutivos en la misma máquina, mismo conjunto y conexión HTTP persistente por proceso. Para cada operación se descartaron tres solicitudes de calentamiento y se midieron 20, desde el cliente hasta leer la respuesta completa. Mediana y desviación estándar poblacional en ms. Tamaño de entrada en bytes XML sin multipart, sumando ambos documentos al comparar. Los GET no tienen carga XML. Se usaron los ejemplos de factura. Para 150 se repitió Item o Detalle numerando NroLinDet y para 30 se envolvieron copias de CFE con Nro distintos en EnvioCFE. Los totales sintéticos no se ajustaron. Se comparó cada carga consigo misma. Los escenarios chilenos grandes se repitieron por separado tras la optimización.

| Operación | Bytes | Base ms | σ base | Final ms | σ final | Δ ms |
|---|---:|---:|---:|---:|---:|---:|
| AR · factura | 658 | 0.917 | 0.114 | 1.036 | 10.747 | +0.119 |
| PY · factura con XSD | 4128 | 2.379 | 0.532 | 2.402 | 0.382 | +0.023 |
| CL · factura con XSD | 1002 | 1.258 | 0.612 | 1.215 | 0.179 | -0.043 |
| UY · factura sin ns | 1258 | 0.977 | 0.095 | 1.021 | 0.197 | +0.044 |
| UY · factura con ns | 1288 | 1.089 | 5.727 | 1.127 | 5.588 | +0.038 |
| UY · 150 ítems | 35399 | 7.799 | 7.398 | 7.780 | 1.162 | -0.019 |
| UY · 30 CFE | 37803 | 10.658 | 2.685 | 8.607 | 1.906 | -2.051 |
| UY · comparar 150 × 2 | 70798 | 39.070 | 8.496 | 35.596 | 9.668 | -3.474 |
| UY · comparar 30 × 2 | 75606 | 40.713 | 23.274 | 43.613 | 14.411 | +2.900 |
| arca/errors?q=10243 | — | 1.643 | 1.059 | 1.129 | 0.063 | -0.514 |
| sifen/errors?q=2441 | — | 1.930 | 1.731 | 0.925 | 0.059 | -1.005 |
| sii/errors?q=RSC | — | 1.370 | 1.668 | 0.670 | 0.061 | -0.700 |
| dgi/errors?q=E04 | — | 1.338 | 0.444 | 0.657 | 0.332 | -0.681 |
| sifen/errors | — | 4.338 | 2.347 | 1.573 | 0.516 | -2.765 |
| CL · 150 repetidos | 44404 | 19.574 | 10.848 | 15.137 | 5.846 | -4.437 |
| CL · comparar 150 × 2 | 88808 | 66.338 | 9.942 | 56.897 | 13.392 | -9.441 |

En la primera prueba chilena de comparación, devolver todos los campos de cada línea y serializar claves completas aun para números únicos elevó el tamaño de respuesta de 335 520 a 512 389 bytes y la mediana de 52,641 a 73,755 ms. Se eliminó la clave serializada para líneas únicas y se resumieron solo pares iguales, conservando los dos documentos y una fila por ocurrencia. La respuesta final midió 345 187 bytes. Las diferencias conservan campos individuales. La tabla muestra la repetición emparejada.

Máximo residente del proceso según VmHWM en /proc, en KiB, para la serie general 427 832 en base y 324 784 en la rama. Para la serie chilena adicional 213 368 y 192 704. Son picos de proceso, no asignaciones por operación. La variabilidad de CPU, carga y recolección impide atribuir mejoras estables. En la comparación de 30 CFE la mediana subió 2,9 ms, dentro de la dispersión observada. No se compararon cifras de equipos distintos.
