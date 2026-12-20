public record SifenReport(List<SifenDocument> Documents, List<SifenResult> Results);
public record SifenResult(string Code, string Message, string State, string Cdc, string Protocol, string Date, string Scope, string Outcome);
public record CdcPart(string Field, string Actual, string? Expected);
public record SifenDocument(string Version, string Type, string Number, string Cdc, Dictionary<string, string> Fields, List<Dictionary<string, string>> Items, List<Dictionary<string, string>> Links)
{
    public List<CdcPart> Parts { get; init; } = [];
    public List<string> Checks { get; init; } = [];
    public List<string> Skipped { get; init; } = [];
}
