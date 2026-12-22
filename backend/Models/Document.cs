public record Document(XElement Root, Report Report)
{
    public ICountryAnalyzer? Profile { get; init; }
}
public static class Fields
{
    public static IEnumerable<XElement> Nodes(this XElement root, params string[] names) => root.DescendantsAndSelf().Where(n => names.Contains(n.Name.LocalName));
    public static string Get(this XElement root, string names) => root.Nodes(names.Split(' ')).FirstOrDefault(n => !n.HasElements)?.Value.Trim() ?? "";
    public static string Number(this XElement item) => item.Get("CbteDesde CbteNro");
}
