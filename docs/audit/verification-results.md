# Registro de verificación

21/12/2026 UTC según el reloj del entorno. Rama inicial work limpia, HEAD 2f6f7fbdf289aebc2092ad8b10e38b3c43ffd4dd. La referencia remota local origin/main estaba atrasada en 489603b. GitHub y git ls-remote confirmaron main en el HEAD analizado. Rama nueva audit/comprehensive-project-review.

SDK existente en /workspace/.dotnet8 por PATH y DOTNET_ROOT. DOTNET_CLI_HOME y HOME en /workspace/.cli, paquetes en /workspace/.nuget/packages y caché npm en /tmp/npmcache. Sin cambios a global.json, manifiestos ni lock. Duraciones de pared del intento indicado, en segundos.

|Directorio|Comando|Salida|s|Resultado|
|---|---|---:|---:|---|
|Raíz|dotnet --info|0|0,397|SDK 8.0.428, host 8.0.34, Debian 13 x64|
|Raíz|dotnet restore|0|2,083|Al día|
|Raíz|dotnet build|0|11,721|0 advertencias y 0 errores|
|Raíz|dotnet test|0|11,702|363 aprobadas, 0 fallidas, 0 omitidas. Ejecución interna 2 s.|
|Raíz|dotnet format whitespace --no-restore --verify-no-changes|0|4,055|Sin diferencias|
|Raíz|dotnet list package --vulnerable --include-transitive|0|5,617|api.nuget.org, sin avisos para Api ni Tests|
|Raíz|dotnet test --no-build --collect:"Code Coverage" --results-directory /tmp/cov --logger trx|0|11,895|TRX y binario de cobertura|
|Raíz|dotnet test --no-build --collect:"Code Coverage;Format=Cobertura" --results-directory /tmp/cc2|0|7,903|363/363, paquetes Api y Tests con clases|
|frontend|node --version|0|0,065|v24.22.3|
|frontend|npm --version|0|0,198|11.19.1|
|frontend|npm ci|0|6,029|44 paquetes, aviso allowScripts de esbuild 0.28.2|
|frontend|npm run build|0|10,369|tsc y Vite, JS 261,53 kB, gzip 83,19 kB|
|frontend|npx prettier --check src smoke.mjs|0|1,985|Conforme|
|frontend|npm audit|0|0,854|0 vulnerabilidades notificadas|
|frontend|npm outdated|1|4,451|TypeScript 5.9.3 y Vite 7.3.8 coinciden con wanted. Latest 7.1.2 y 8.4.5.|
|frontend|npm run dev|activo durante pruebas|—|localhost 5173 con proxy|
|backend|dotnet bin/Debug/net8.0/Api.dll --urls http://localhost:5050|activo durante pruebas|—|Production en loopback|
|frontend|npm run smoke|0|14,824|Chromium local aislado, escritorio y móvil. Sin script lint definido.|

## Incidencias de entorno y alcance

La primera pasada falló por mutex NuGet-Migrations y caché npm no escribible. Restore, build y test salieron 1, listado NuGet 134, npm ci 254, build web 127 y Prettier 1. La comprobación inicial sin recompilar podía usar artefactos previos. Se repitió la serie con permisos del entorno y cachés anteriores. VSTest avisó de VSTEST_ARTIFACTS_DIRECTORY y de la inexistencia de /run/user/1000. Se descartó una primera salida Cobertura vacía en /tmp/cc. La segunda generó tasas y líneas de Api. Ninguna de estas incidencias se contabilizó como defecto funcional. No se ejecutaron actualizaciones ni formateadores en escritura.

Validación HTTP adicional sobre 104 XML versionados, todos 200, clasificados 6 AR, 21 PY, 33 CL y 44 UY. El 200 significa procesamiento, incluso para casos negativos. GET sobre analyze devolvió 405, q de 121 caracteres devolvió 400 en DGI y Swagger respondió 200. Se comprobaron cuatro pares factura/nota en ambos sentidos, sustituciones sintéticas y [14 series](performance-audit.md). Ver [fichas](improvement-backlog.md) para condiciones y evidencia. Sin pruebas de producción.

curl en el entorno devolvió fallo de túnel para organismos fiscales, incluido CONNECT 403 en DGI. Se reintentó y se usó extracción pública de TinyFish. Se pudo leer el índice DGI y, tras un primer timeout, los tres PDF funcionales. No se obtuvo el ZIP oficial verificable. Ver el [inventario fiscal](fiscal-audit.md). No se enviaron documentos a esos sitios.
