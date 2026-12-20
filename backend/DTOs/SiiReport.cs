public record SiiReport(List<SiiDocument> Documents, List<Dictionary<string, string>> Results);
public record SiiDocument(string Number, string Type, Dictionary<string, string> Data, List<Dictionary<string, string>> Items, List<Dictionary<string, string>> Links, List<Dictionary<string, string>> Taxes, List<string> Checks, List<string> Skipped);
