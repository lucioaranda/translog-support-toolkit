using static DgiXml;
public class Uruguay(DgiCatalog catalog) : ICountryAnalyzer
{
    public string Country => "Uruguay · DGI";
    public bool Matches(XElement root) => DgiSecurity.Payloads(root).Any();
    public void Inspect(XElement root, Report report)
    {
        var dgi = report.Dgi = new([], []);
        foreach (var p in DgiSecurity.Payloads(root))
        {
            if (p.Annotation<List<Issue>>() is { } issues) report.Issues.AddRange(issues);
            dgi.Signatures.AddRange(p.Annotations<DgiSignature>());
            var kind = p.Name.LocalName;
            var card = Read(p.UyChild("Caratula"));
            card["Formato"] = kind;
            if (kind != "CFE") dgi.Results.Add(card);
            if (kind is "EnvioCFE" or "CFE")
            {
                var docs = kind == "CFE" ? new[] { p } : p.Elements(p.Name.Namespace + "CFE").ToArray();
                if (kind == "EnvioCFE" && card.Num("CantCFE") != docs.Length) report.Issues.Add(new("Advertencia", "Cantidad de CFE distinta de la carátula.", "Sobre", Field: "CantCFE", Path: PathOf(p) + "/Caratula/CantCFE", Source: "DGI · Sobre v05 · https://www.efactura.dgi.gub.uy/files/Formato_Sobre_v05_pdf?es", Value: card.Val("CantCFE"), Expected: docs.Length.ToString()));
                foreach (var doc in docs)
                {
                    var data = DgiValidator.Analyze(doc, report, catalog);
                    dgi.Documents.Add(data);
                    if (card.Val("RUCEmisor") != "" && card.Val("RUCEmisor") != data.Fields.Val("RUCEmisor")) report.Issues.Add(new("Advertencia", "Emisor distinto del sobre.", "Sobre", data.Identity));
                }
            }
            else if (kind == "Reporte")
            {
                foreach (var group in p.Elements().Where(x => x.Name.LocalName.StartsWith("Rsmn_")))
                {
                    var summary = Read(group, group.UyChild("RsmnData"));
                    summary["Grupo"] = group.Name.LocalName;
                    dgi.Results.Add(summary);
                    if (summary.Num("CantDocsUtil") is decimal used && summary.Num("CantDocsEmi") is decimal count && summary.Num("CantDocsAnulados") is decimal voided && used != count + voided) report.Issues.Add(new("Advertencia", "Utilizados distintos de emitidos más anulados.", "Reporte", Field: "CantDocsUtil"));
                    foreach (var range in group.Nodes("RDU_Item", "RDA_Item"))
                        if (Read(range).Num("NroDesde") > Read(range).Num("NroHasta")) report.Issues.Add(new("Advertencia", "Rango invertido en reporte diario.", "Reporte", Field: "NroHasta", Path: PathOf(range) + "/NroHasta", Source: "DGI · Reporte v13.2 · https://www.efactura.dgi.gub.uy/files/formato_reporte_cfe_v13_2-pdf?es"));
                }
            }
            else
            {
                if (kind == "ACKCFE" && card.Num("CantResponden") is decimal responses && responses != p.Elements(p.Name.Namespace + "ACKCFE_Det").Count()) report.Issues.Add(new("Advertencia", "Cantidad de respuestas distinta de la declarada.", "Respuesta", Field: "CantResponden"));
                foreach (var detail in p.Elements(p.Name.Namespace + (kind == "ACKCFE" ? "ACKCFE_Det" : "Detalle")))
                {
                    var data = Read(detail);
                    data["Formato"] = kind;
                    data["RUCEmisor"] = card.Val("RUCEmisor");
                    dgi.Results.Add(data);
                    foreach (var node in detail.Nodes("Estado", "Motivo").Where(x => !x.HasElements))
                    {
                        var scope = node.Name.LocalName == "Estado" ? kind switch { "ACKCFE" => "EstadoACKCFEType", "ACKSobre" => "EstadoACKSobreType", _ => "EstadoACKRepType" } :
                        kind switch { "ACKSobre" => "RechazoSobreType", "ACKRepDiario" => "RechazoRepType", _ => node.Parent!.Name.LocalName == "ObsCFC" ? "ObsCFCType" : "RechazoCFE_DGIType" };
                        var code = node.Value.Trim();
                        if (scope == "RechazoCFE_DGIType" && code.Length == 3 && code.StartsWith("E") && int.TryParse(code[1..], out var value) && value is >= 20 and <= 60) scope = "RechazoCFE_PartesType";
                        var entry = catalog.Find(scope, code);
                        if (node.Name.LocalName == "Motivo") data["Motivo " + (data.Count + 1)] = code + " · " + Read(node.Parent).Val("Glosa");
                        var msg = node.Name.LocalName == "Estado" ? "Estado declarado" : Read(node.Parent).Val("Glosa") + " " + Read(node.Parent).Val("Detalle");
                        var motive = node.Name.LocalName == "Motivo";
                        var context = scope switch
                        {
                            "RechazoCFE_PartesType" => "Receptor comercial",
                            "RechazoCFE_DGIType" when catalog.Find("RechazoCFE_PartesType", code)?.Entry.Page > 0 => "DGI o receptor",
                            "RechazoSobreType" when code == "S20" => "Receptor",
                            "RechazoSobreType" when code != "S08" => "DGI o receptor",
                            _ => "DGI"
                        };
                        var discrepancy = motive && entry != null && msg.Trim() != "" && !msg.Trim().Equals(entry.Entry.Description, StringComparison.OrdinalIgnoreCase);
                        var explanation = motive && entry != null ? (entry.Source == DgiCatalog.Schema ? "Solo esquema local" : "Lectura condicional v19 · " + context) + " · " + entry.Entry.Description + (discrepancy ? ". Glosa diferente. Revisar edición y remitente." : ". Confirmar edición y remitente.") : entry?.Entry.Description;
                        report.Issues.Add(new(entry?.Entry.Level ?? "Información", motive && entry != null ? (msg.Trim() == "" ? "Sin glosa recibida" : msg.Trim()) : msg.Trim() + " · " + (entry?.Entry.Description ?? "Código desconocido"), "Respuesta", Identity(data, "NroCFE"), node.Name.LocalName, PathOf(node), Code: code, Cause: discrepancy ? null : entry?.Guide.Cause, Recommendation: discrepancy ? "Contrastar glosa, remitente y edición del acuse original antes de modificar el comprobante." : motive && entry != null ? "Confirmar contexto antes de actuar. " + entry.Guide.Recommendation : entry?.Guide.Recommendation, Source: entry?.Source, Description: motive && entry != null && DgiCatalog.Previous(code) is string previous ? explanation + " " + previous : explanation, Origin: "Acuse declarado · XML"));
                    }
                }
            }
        }
        foreach (var g in dgi.Documents.GroupBy(d => d.Identity).Where(g => g.Key != "" && g.Count() > 1)) report.Issues.Add(new("Advertencia", "Identidad fiscal duplicada.", "Lote", g.Key));
        var first = dgi.Documents.FirstOrDefault()?.Fields ?? dgi.Results.FirstOrDefault();
        if (first != null) foreach (var key in "Formato TipoCFE Tipo RUCEmisor RznSoc DocRecep FchEmis TpoMoneda MntTotal MntPagar".Split()) if (first.Val(key) != "") report.Data[key] = first[key];
    }
}
