using static ArcaXml;
public class Analysis(IEnumerable<ICountryAnalyzer> analyzers)
{
    public Document Read(IFormFile file, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        var root = SafeXml.Load(file);
        var names = root.DescendantsAndSelf().Select(n => n.Name.LocalName).ToHashSet();
        var candidates = analyzers.Where(a => a.Matches(root)).OrderBy(a => a.Country).ToArray();
        string[] anchors = ["CFE", "EnvioCFE", "ACKCFE", "ACKSobre", "ACKRepDiario", "Reporte", "DTE", "EnvioDTE", "SetDTE", "EnvioBOLETA", "RespuestaDTE", "rDE", "rProtDe", "rEve", "DE"];
        bool Strong(ICountryAnalyzer a) => a switch
        {
            Uruguay => true,
            Chile => names.Overlaps(anchors[6..11]) || names.Contains("TipoDTE") && names.Contains("RUTEmisor"),
            Paraguay => names.Overlaps(anchors[11..]) || names.Contains("dCodRes") || names.Contains("iTiDE"),
            Argentina => names.Any(n => n.StartsWith("FECAE", StringComparison.Ordinal) || n.StartsWith("FEComp", StringComparison.Ordinal) || n is "FeCAEReq" or "FEDetResponse") || root.DescendantsAndSelf().Any(n => n.Name.NamespaceName == "http://ar.gov.afip.dif.FEV1/"),
            _ => false
        };
        var strong = candidates.Where(Strong).ToArray();
        var selected = strong.Length > 0 ? strong : candidates;
        // Un par genérico Obs/Code no identifica por sí solo a WSFE.
        if (strong.Length == 0 && candidates is [Argentina] && !names.Overlaps(["CbteDesde", "CondicionIVAReceptorId", "FeCabResp"]))
            selected = [];
        var profile = selected.Length == 1 ? selected[0] : null;
        var namespaces = root.DescendantsAndSelf().Select(n => n.Name.NamespaceName).Distinct().Select(ns => ns switch
        {
            "http://ar.gov.afip.dif.FEV1/" => "ARCA",
            "http://cfe.dgi.gub.uy" => "DGI",
            "http://www.sii.cl/SiiDte" => "SII",
            "http://ekuatia.set.gov.py/sifen/xsd" => "SIFEN",
            _ => null
        }).OfType<string>().ToArray();
        var ambiguous = selected.Length > 1 || namespaces.Length > 1 || profile != null && namespaces.Any(ns => !profile.Country.Contains(ns));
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
            _ => "Fragmento"
        };
        report.Data["Identificación"] = (names.Contains("Envelope") ? "SOAP · " : "") + (ambiguous ? "Ambigua" : profile == null ? "Desconocida" : kind + (strong.Length == 1 ? " · evidencia estructural" : " · parcial")) + " · " + marker;
        if (profile == null && !ambiguous && candidates is [Argentina])
            foreach (var fragment in root.Nodes("Err", "Obs", "Evt").Where(n => n.Child("Code") != null).Take(100))
                report.Issues.Add(new(fragment.Name.LocalName == "Evt" ? "Evento" : "Información", fragment.Field("Msg"), "Fragmento", Path: ArcaXml.PathOf(fragment), Code: fragment.Field("Code"), Description: "País y servicio sin confirmar. Sin interpretación fiscal.", Origin: "XML"));
        if (ambiguous || candidates.Length > 1)
            report.Issues.Add(new("Advertencia", (ambiguous ? "Identificación ambigua. Solo análisis estructural. " : "Prevalece la estructura fiscal sobre marcadores débiles. ") + string.Join(", ", candidates.Select(a => a.Country).Concat(namespaces)), "Identificación", Field: marker, Origin: "Local"));
        cancellation.ThrowIfCancellationRequested();
        if (report.Dgi != null || report.Sii != null || report.Sifen != null || report.Arca != null) return new(root, report);
        foreach (var n in root.DescendantsAndSelf().Where(n => !n.HasElements && string.IsNullOrWhiteSpace(n.Value) && n.Name.LocalName != "CondicionIVAReceptorId"))
            report.Issues.Add(new("Advertencia", $"Campo vacío: {n.Parent?.Name.LocalName}/{n.Name.LocalName} (línea {((System.Xml.IXmlLineInfo)n).LineNumber})."));
        return new(root, report);
    }
}
