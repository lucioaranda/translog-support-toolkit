public class Paraguay(SifenCatalog catalog) : Profile("Paraguay · SIFEN", "rDE DE dNumIDRec dCdCDERef iTiDE rProtDe dCodRes dCodResLot gResProcLot gResProcLote gResProcEV rEnviEventoDe rEve rGesEve dEstRes", "dDesTiDE iTiDE|dNomEmi|dRucEm|dNomRec|dNumIDRec dRucRec|dFeEmiDE|cMoneOpe|dTiCam|dTotIVA|dTotGralOpe dTotOpe"), ICountryAnalyzer
{
    public string CountryCode => "PY";
    public string Authority => "SIFEN";
    public string XmlNamespace => "http://ekuatia.set.gov.py/sifen/xsd";
    public bool Strong(XElement root, HashSet<string> names) => names.Overlaps(["rDE", "rProtDe", "rEve", "DE", "dCodRes", "iTiDE"]);
    public List<Row> CompareFiscal(Document left, Document right) => SifenComparator.Compare(left.Report, right.Report);
    public override void Inspect(XElement root, Report report)
    {
        var py = report.Sifen = new([], []);
        if (root.Nodes("DE").Count() > 100 || root.Nodes("dCodRes", "dCodResLot", "dEstRes").Count() > 1000 || root.Nodes("gCamItem", "gCamDEAsoc").Any(n => n.Ancestors().Any(a => a.Name.LocalName is "gCamItem" or "gCamDEAsoc")) || root.Nodes("DE").Any(n => n.Ancestors().Any(a => a.Name.LocalName == "DE"))) throw new InvalidDataException("Lote demasiado grande o documentos anidados.");
        if (root.Nodes("DE").SelectMany(d => d.Descendants()).Any(n => !n.HasElements && n.Value.Length > 4096)) throw new InvalidDataException("Campo de DE demasiado extenso.");
        foreach (var de in root.Nodes("DE").Where(x => !x.Ancestors().Any(p => p.Name.LocalName == "DE")))
        {
            var doc = SifenXml.Parse(de);
            py.Documents.Add(doc);
            new SifenValidator(catalog, report, doc, de).Validate();
        }
        if (py.Documents.Count == 1)
        {
            var d = py.Documents[0];
            report.Data["Tipo"] = d.Type; report.Data["Número"] = d.Number; report.Data["CDC"] = d.Cdc;
            foreach (var (label, field) in new[] { ("Timbrado", "dNumTim"), ("Fecha", "dFeEmiDE"), ("Emisor", "dNomEmi"), ("Receptor", "dNomRec"), ("Moneda", "cMoneOpe"), ("IVA", "dTotIVA"), ("Total", "dTotGralOpe") })
                if (d.Fields.TryGetValue(field, out var value)) report.Data[label] = value;
        }
        foreach (var group in py.Documents.Where(d => d.Cdc != "").GroupBy(d => d.Cdc).Where(g => g.Count() > 1))
            report.Issues.Add(new("Advertencia", "CDC repetido en el archivo. No se puede vincular de forma inequívoca.", "CDC", Cdc: group.Key));
        SifenResponses.Read(root, report, catalog);
        report.Data["Documentos"] = py.Documents.Count.ToString();
        report.Data["Resultados"] = py.Results.Count.ToString();
        if (py.Documents.Count + py.Results.Count == 0 && !root.Nodes("rEve").Any())
        {
            var ev = root.Nodes("rEve", "rGesEve", "rEnviEventoDe").Any();
            report.Issues.Add(new("Advertencia", ev ? "Evento identificado. Registro y plazos sin verificar." : "Fragmento sin DE ni resultado identificable. Validación fiscal no realizada.", "Estructura XML"));
        }
    }
}
