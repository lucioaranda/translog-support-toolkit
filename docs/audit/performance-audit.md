# Rendimiento local

Debian 13 x64, EPYC 9V74, cuota de 2 CPU y 8 GiB, .NET 8.0.34 Debug en entorno Production, Kestrel local. Cliente Python http.client con conexión persistente, secuencial, sin concurrencia. Por fila se descartaron tres calentamientos y se midieron 20 respuestas HTTP 200 con perf_counter desde el envío hasta leer el cuerpo, incluida serialización y transporte local. Desviación poblacional. Entradas en bytes de XML UTF-8 sumadas, sin multipart. Salida en bytes JSON. Tiempos en ms.

|Caso|Entrada|Salida|Media|Mediana|Desv.|Mín.|Máx.|
|---|---:|---:|---:|---:|---:|---:|---:|
| AR · factura | 658 | 3344 | 1.296 | 0.645 | 1.855 | 0.486 | 8.786 |
| PY · factura con XSD | 4128 | 8425 | 2.666 | 2.786 | 1.053 | 1.382 | 5.938 |
| CL · factura con XSD | 1002 | 4645 | 1.386 | 1.311 | 0.373 | 1.116 | 2.943 |
| UY · factura sin ns | 1258 | 3123 | 1.483 | 1.074 | 1.087 | 0.990 | 5.282 |
| UY · factura con ns | 1288 | 3868 | 1.311 | 1.200 | 0.255 | 1.118 | 2.002 |
| UY · 150 ítems | 35399 | 54568 | 9.419 | 9.071 | 2.777 | 5.535 | 20.663 |
| UY · 30 CFE | 37803 | 68870 | 12.306 | 12.016 | 1.692 | 9.862 | 15.860 |
| UY · comparar 150 × 2 | 70798 | 347275 | 29.320 | 27.133 | 11.397 | 15.195 | 76.042 |
| UY · comparar 30 × 2 | 75606 | 371742 | 13.437 | 13.161 | 1.267 | 11.558 | 16.129 |
| arca/errors?q=10243 | — | 677 | 0.672 | 0.607 | 0.219 | 0.492 | 1.555 |
| sifen/errors?q=2441 | — | 616 | 1.902 | 0.763 | 3.972 | 0.378 | 18.421 |
| sii/errors?q=RSC | — | 425 | 0.581 | 0.561 | 0.138 | 0.389 | 0.859 |
| dgi/errors?q=E04 | — | 978 | 0.525 | 0.500 | 0.092 | 0.413 | 0.776 |
| sifen/errors | — | 329879 | 1.720 | 1.732 | 0.274 | 1.288 | 2.186 |

## Cómo repetir

1. Iniciar el backend compilado desde backend con dotnet bin/Debug/net8.0/Api.dll --urls http://localhost:5050. Usar original y compared en POST /api/xml/analyze o compare. Para GET anteponer /api/ a la ruta de la tabla.
2. Leer los ejemplos arca-factura, py-factura, cl-factura y uy-factura como texto. La variante UY añade xmlns de http://cfe.dgi.gub.uy a CFE. Los esquemas pueden producir observaciones, se mide el recorrido completo.
3. Sobre la versión UY sin namespace reemplazar Item por 150 copias contiguas numeradas con NroLinDet 1…150 y CantLinDet 150. Mantener cabecera y totales para reproducir la carga. Para el otro caso concatenar 30 CFE originales con Nro 1001…1030 dentro de EnvioCFE precedidos de Caratula con CantCFE 30. Comparar cada variante consigo misma.
4. Usar multipart con límite audit5, filename a.xml y Content-Type application/xml. Repetir cada serie con servidor caliente. Las diferencias pequeñas como las dos variantes UY están dentro de la dispersión. No aislar el coste de XSD restando medias.

En la corrida TRX con cobertura se midieron los tests completos ChileTests.Signature 189,0 ms, ParaguayTests.Signature 341,3 ms y UruguayTests.SignedReport 154,8 ms. Una observación de cada uno incluye creación de clave y certificado efímeros, firma, solicitudes y aserciones. No son latencias unitarias de verificación. No se aisló memoria por petición, arranque de catálogos en frío, render ni descarga. No extrapolar a equipos de soporte.

## Costes y prioridades

La comparación del documento de 150 ítems genera 4,9 veces los bytes de ambos XML y tarda 27,1 ms de mediana. La respuesta de catálogo SIFEN entero ocupa 329 879 bytes frente a 616 filtrada. Primero reducir trabajo de presentación diferido (PERF-001). No se midió saturación que justifique cambiar el motor.

SafeXml materializa árbol, cadenas y, según perfil, un segundo DOM. Flatten conserva rutas completas y ordena filas. El coste depende de la longitud acumulada de rutas y del ordenamiento O(r log r). SiiXml.PathOf y SifenXml.PathOf cuentan hermanos anteriores, potencialmente cuadráticos por serie. SiiComparator.Pair y Unique de SIFEN repiten búsquedas por documento, DGI usa ToLookup y luego compara campos. ArcaCatalog.Search ordena en cada petición. Los demás recorren entradas y construyen texto. Esquemas y catálogos amortizan la carga en el proceso. Medir asignaciones y tiempos por etapa antes de indexar, conservar cuotas y probar casos de muchas diferencias además de igualdad. En lotes futuros separar archivos, cancelar por trabajo y aplicar contrapresión.
