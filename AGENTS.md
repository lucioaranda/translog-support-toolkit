# Convenciones de desarrollo

- Mantener la interfaz, diagnósticos y documentación en español. Usar TypeScript estricto y C# con referencias anulables.
- Conservar la separación de frontend y API. Actualizar DTOs, tipos TypeScript, Swagger y pruebas al cambiar contratos.
- Registrar cada perfil nuevo como ICountryAnalyzer en Program.cs. Mantener los controles generales en Validators y la lógica de comparación en Comparators. Documentar fuentes, supuestos y límites de cualquier regla fiscal.
- No activar DTD, entidades externas, ejecución de contenido ni registros con documentos o credenciales. Ocultar secretos antes de extraer valores. Nunca sobrescribir XML firmados ni versionar datos reales.
- Usar ejemplos sintéticos. No conectar servicios fiscales ni bases de producción. La persistencia futura debe quedar detrás de interfaces.
- Ejecutar dotnet build y dotnet test desde la raíz. En frontend ejecutar npm ci, npm run build y, con servidores locales y Chromium aislado, npm run smoke. Comprobar ambos temas y pantalla móvil. Formatear con dotnet format whitespace y npx prettier --write src.
