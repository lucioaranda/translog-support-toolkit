using static ArcaXml;
public class Analysis(IEnumerable<ICountryAnalyzer> analyzers)
{
    public Document Read(IFormFile file, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        var root = SafeXml.Load(file);
        var names = root.DescendantsAndSelf().Select(n => n.Name.LocalName).ToHashSet();
        var candidates = analyzers.Where(a => a.Matches(root)).OrderBy(a => a.Authority).ToArray();
        string[] anchors = ["FEXAuthorize", "FEXAuthorizeResponse", "FEXAuthorizeResult", "CFE", "EnvioCFE", "ACKCFE", "ACKSobre", "ACKRepDiario", "Reporte", "DTE", "EnvioDTE", "SetDTE", "EnvioBOLETA", "RespuestaDTE", "rDE", "rProtDe", "rEve", "DE"];
        var strong = candidates.Where(a => a.Strong(root, names)).ToArray();
        var selected = strong.Length > 0 ? strong : candidates;
        // Un par genérico Obs/Code no identifica por sí solo a WSFE.
        if (strong.Length == 0 && candidates is [{ Authority: "ARCA" }] && !names.Overlaps(["CbteDesde", "CondicionIVAReceptorId", "FeCabResp"]))
            selected = [];
        var profile = selected.Length == 1 ? selected[0] : null;
        var uris = root.DescendantsAndSelf().Select(n => n.Name.NamespaceName).ToHashSet();
        var namespaces = analyzers.Where(a => uris.Contains(a.XmlNamespace)).Select(a => a.Authority).Distinct().ToArray();
        var ambiguous = selected.Length > 1 || namespaces.Length > 1 || profile != null && namespaces.Any(ns => profile.Authority != ns);
        if (ambiguous) profile = null;
        var report = new Report(profile?.Country ?? "Sin identificar", new(), [new("Información", "XML bien formado.")], root.ToString());
        cancellation.ThrowIfCancellationRequested();
        profile?.Inspect(root, report);
        var marker = root.DescendantsAndSelf().Select(n => n.Name.LocalName).FirstOrDefault(n => anchors.Contains(n) || n.StartsWith("FECAE", StringComparison.Ordinal)) ?? root.Name.LocalName;
        var kind = marker switch
        {
            "EnvioCFE" or "EnvioDTE" or "EnvioBOLETA" => "Sobre",
            "SetDTE" => "Lote",
            "rEve" => "Evento",
            "CFE" or "DTE" or "rDE" or "Reporte" => "Documento",
            _ when marker.StartsWith("ACK") || marker.EndsWith("Response") || marker.EndsWith("Result") || marker == "rProtDe" => "Respuesta",
            _ when marker.StartsWith("FECAE") => "Solicitud",
            "FEXAuthorize" => "Solicitud de exportación",
            _ => "Fragmento"
        };
        report.Data["Identificación"] = (names.Contains("Envelope") ? "SOAP · " : "") + (ambiguous ? "Ambigua" : profile == null ? "Desconocida" : kind + (strong.Length == 1 ? " · evidencia estructural" : " · parcial")) + " · " + marker;
        if (profile == null && !ambiguous && candidates is [{ Authority: "ARCA" }])
            foreach (var fragment in root.Nodes("Err", "Obs", "Evt").Where(n => n.Child("Code") != null).Take(100))
                report.Issues.Add(new(fragment.Name.LocalName == "Evt" ? "Evento" : "Información", fragment.Field("Msg"), "Fragmento", Path: ArcaXml.PathOf(fragment), Code: fragment.Field("Code"), Description: "País y servicio sin confirmar. Sin interpretación fiscal.", Origin: "XML"));
        if (ambiguous || candidates.Length > 1)
            report.Issues.Add(new("Advertencia", (ambiguous ? "Identificación ambigua. Solo análisis estructural. " : "Prevalece la estructura fiscal sobre marcadores débiles. ") + string.Join(", ", candidates.Select(a => a.Country).Concat(namespaces)), "Identificación", Field: marker, Origin: "Local"));
        cancellation.ThrowIfCancellationRequested();
        if (profile == null)
            foreach (var n in root.DescendantsAndSelf().Where(n => !n.HasElements && string.IsNullOrWhiteSpace(n.Value) && n.Name.LocalName != "CondicionIVAReceptorId"))
                report.Issues.Add(new("Advertencia", $"Campo vacío: {n.Parent?.Name.LocalName}/{n.Name.LocalName} (línea {((System.Xml.IXmlLineInfo)n).LineNumber}).", Field: n.Name.LocalName, Path: PathOf(n), Value: "", Kind: Diagnosis.Empty));
        Diagnosis.Complete(report, profile);
        Transmission.Classify(report, root);
        return new(root, report) { Profile = profile };
    }
}
