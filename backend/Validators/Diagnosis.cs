// El tipo describe la evidencia. La gravedad sigue siendo la del control original.
public static class Diagnosis
{
    public const string Missing = "required_missing", Empty = "empty", Format = "invalid_format",
        Invalid = "invalid_value", Conflict = "incompatible_fields", Amount = "amount_mismatch",
        Review = "unverified", Warning = "warning", Reported = "reported";

    public static string Field(bool exists, string? value, string failure = Invalid) =>
        !exists ? Missing : string.IsNullOrWhiteSpace(value) ? Empty : failure;

    // Los campos descriptivos de catálogo y los códigos externos libres no son claves.
    static string? KeyPart(string? value) => value is { Length: > 0 and <= 64 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-') ? value : null;

    public static void Complete(Report report, ICountryAnalyzer? profile)
    {
        report.CountryCode = profile?.CountryCode;
        report.Authority = profile?.Authority;
        for (int i = 0; i < report.Issues.Count; i++)
        {
            var issue = report.Issues[i];
            var kind = issue.Kind ?? issue.Severity switch
            {
                "warning" => Warning,
                "error" => issue.Field == null ? "validation_error" : Invalid,
                "success" => "passed",
                _ => "information"
            };
            var action = kind switch
            {
                Reported => null,
                Missing or Empty => "Completar el campo en el origen y regenerar el XML.",
                Format => "Corregir el formato del campo antes de transmitir.",
                Amount => "Revisar los componentes del importe y el redondeo en la moneda del XML.",
                Conflict => "Revisar los datos relacionados en el documento de origen.",
                Review => "Confirmar la condición con la fuente indicada antes de modificar el documento.",
                _ when issue.Severity is "warning" or "error" => "Contrastar el dato con el documento de origen y la referencia aplicable.",
                _ => null
            };
            var target = kind == Reported ? null : KeyPart(issue.Field);
            report.Issues[i] = issue with
            {
                CountryCode = report.CountryCode,
                Authority = report.Authority,
                Kind = kind,
                RuleId = string.Join(".", new[] { report.Authority ?? "XML", kind, target, KeyPart(issue.Code) }.Where(x => !string.IsNullOrWhiteSpace(x))),
                Recommendation = string.IsNullOrWhiteSpace(issue.Recommendation) ? action : issue.Recommendation
            };
        }
    }
}
