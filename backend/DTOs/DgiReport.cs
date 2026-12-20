public record DgiReport(List<DgiDocument> Documents, List<Dictionary<string, string>> Results);
public record DgiDocument(string Kind, string Identity, Dictionary<string, string> Fields, List<Dictionary<string, string>> Items, List<Dictionary<string, string>> References);
