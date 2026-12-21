public class Analysis(IEnumerable<ICountryAnalyzer> analyzers)
{
    public Document Read(IFormFile file, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        var root = SafeXml.Load(file);
        var profile = analyzers.FirstOrDefault(a => a.Matches(root));
        var report = new Report(profile?.Country ?? "Sin identificar", new(), [new("Información", "XML bien formado.")], root.ToString());
        cancellation.ThrowIfCancellationRequested();
        profile?.Inspect(root, report);
        cancellation.ThrowIfCancellationRequested();
        if (report.Dgi != null || report.Sii != null || report.Sifen != null || report.Arca != null) return new(root, report);
        foreach (var n in root.DescendantsAndSelf().Where(n => !n.HasElements && string.IsNullOrWhiteSpace(n.Value) && n.Name.LocalName != "CondicionIVAReceptorId"))
            report.Issues.Add(new("Advertencia", $"Campo vacío: {n.Parent?.Name.LocalName}/{n.Name.LocalName} (línea {((System.Xml.IXmlLineInfo)n).LineNumber})."));
        return new(root, report);
    }
}
