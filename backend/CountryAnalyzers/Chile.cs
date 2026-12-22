using static SiiXml;
public class Chile(SiiCatalog? catalog = null) : ICountryAnalyzer
{
    public string CountryCode => "CL";
    public string Authority => "SII";
    public string XmlNamespace => "http://www.sii.cl/SiiDte";
    public bool Strong(XElement root, HashSet<string> names) => names.Overlaps(["DTE", "EnvioDTE", "SetDTE", "EnvioBOLETA", "RespuestaDTE"]) || names.Contains("TipoDTE") && names.Contains("RUTEmisor");
    public List<Row> CompareFiscal(Document left, Document right) => SiiComparator.Compare(left, right);
    public string Country => "Chile · SII";
    public bool Matches(XElement root) => root.Nodes("DTE", "EnvioDTE", "EnvioBOLETA", "SetDTE", "TipoDTE", "RUTEmisor", "RespuestaDTE", "RESULTADO_ENVIO", "Recibo", "EnvioRecibos", "DocumentoRecibo", "RESP_HDR", "RECEPCIONDTE").Any();
    public void Inspect(XElement root, Report report)
    {
        var cl = report.Sii = new([], []);
        if (root.Annotation<List<Issue>>() is { } issues) report.Issues.AddRange(issues);
        var bodies = Bodies(root);
        if (bodies.Length > 100 || bodies.Any(n => n.Ancestors().Any(a => bodies.Contains(a)))) throw new InvalidDataException("Se admiten hasta 100 DTE sin anidar.");
        var keys = new HashSet<string>();
        foreach (var body in bodies)
        {
            var d = new SiiValidator(body, report);
            d.Validate(!keys.Add(Key(body)));
        }
        if (bodies.Length == 1) foreach (var entry in cl.Documents[0].Data) report.Data[entry.Key] = entry.Value;
        else if (bodies.Length > 1) report.Data["Documentos"] = bodies.Length.ToString();
        foreach (var set in root.Nodes("SetDTE"))
        {
            var cover = set.Cl("Caratula");
            var group = set.Many("DTE").SelectMany(Bodies).ToArray();
            void Warn(string field, string message) => report.Issues.Add(new("Error", message, "Envío", Field: field, Path: PathOf(cover ?? set), Recommendation: "Revisar Caratula y los DTE del conjunto.", Source: SiiCatalog.Format));
            if (cover != null && Date(cover.Read("FchResol")) == null) Warn("FchResol", "Fecha de resolución ausente o incorrecta.");
            if (cover == null || group.Length == 0) Warn("SetDTE", "Falta carátula o contenido.");
            foreach (var f in new[] { "RutEmisor", "RutEnvia", "RutReceptor" }) if (!ValidRut(cover.Read(f))) Warn(f, "RUT ausente o incorrecto en carátula.");
            foreach (var doc in group) if (Rut(cover.Read("RutEmisor")) != Rut(doc.Cl("Encabezado").Cl("Emisor").Read("RUTEmisor"))) Warn("RutEmisor", "Emisor distinto en " + Key(doc));
            var totals = cover.Many("SubTotDTE");
            var types = group.Select(x => x.Cl("Encabezado").Cl("IdDoc").Read("TipoDTE")).ToArray();
            foreach (var type in types.Union(totals.Select(t => t.Read("TpoDTE"))))
            {
                var matches = totals.Where(t => t.Read("TpoDTE") == type).ToArray();
                int count = types.Count(t => t == type);
                if (matches.Length != 1 || matches[0].Amount("NroDTE") != count) Warn("NroDTE", $"SubTotDTE de tipo {type} no coincide. Se encontraron {count}.");
            }
            cl.Results.Add(Map(cover));
        }
        SiiResponses.Read(root, report, catalog ?? new());
        if (bodies.Length == 0 && cl.Results.Count == 0)
        {
            report.Issues.Add(new("Advertencia", "Sin un cuerpo DTE o respuesta reconocible."));
            foreach (var t in root.Nodes("Totales")) if (t.Elements().All(e => e.Name.LocalName is "MntTotal" or "MntNeto" or "IVA" or "MntExe" or "TasaIVA"))
                    Arithmetic.Check(t, report, "Totales", "MntTotal", t.Get("MntExe") == "" ? "MntNeto IVA" : "MntNeto IVA MntExe");
        }
    }
}
