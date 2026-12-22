public static class ArcaResponseValidator
{
    public static void Check(XElement root, Report report, ArcaCatalog catalog, Dictionary<XElement, ArcaVoucher> contexts)
    {
        foreach (var x in root.Nodes("Err", "Obs", "Evt", "Errors", "Observaciones", "Events"))
        {
            if (x.Child("Code") == null && x.Child("Msg") == null) continue;
            var level = x.Name.LocalName switch { "Err" or "Errors" => "Error", "Obs" or "Observaciones" => "Observación", _ => "Evento" };
            var code = x.Field("Code");
            var scope = x.Ancestors().Select(n => n.Name.LocalName).Reverse().FirstOrDefault(n => n.StartsWith("FECAE") || n.StartsWith("FEComp") || n.StartsWith("FEParam")) switch
            {
                null => "Sin servicio",
                string s when s.StartsWith("FECompConsultar") => "Consulta",
                string s when s.StartsWith("FEParamGetCotizacion") => "Cotización",
                string s when s.StartsWith("FEParamGetCondicionIvaReceptor", StringComparison.OrdinalIgnoreCase) => "Parámetros IVA",
                string s when s.StartsWith("FEParam") => "Parámetros",
                string s when !s.StartsWith("FECAEA") => "CAE",
                string s when s.Contains("SinMovimiento") => "CAEA sin movimiento",
                string s when s.StartsWith("FECAEAConsultar") => "CAEA Consulta",
                string s when s.StartsWith("FECAEASolicitar") => "CAEA Solicitud",
                _ => "CAEA"
            };
            var entry = level == "Evento" ? null : catalog.Lookup(code, scope, level);
            var guide = entry == null ? null : catalog.Guide(entry);
            var item = x.Ancestors().FirstOrDefault(contexts.ContainsKey);
            var v = item == null ? null : contexts[item];
            var fields = entry?.Fields;
            var sent = fields?.Contains("CbteAsoc") == true ? null : v?.Fields.Where(p => fields?.Contains("<" + p.Key + ">") == true).Select(p => $"{p.Key}={p.Value}");
            var path = item == null ? ArcaXml.PathOf(x) : v!.Path + "/" + string.Join("/", x.AncestorsAndSelf().TakeWhile(n => n != item).Reverse().Select(n => n.Name.LocalName));
            report.Issues.Add(new(level, x.Field("Msg"), entry?.Category ?? "Mensajes de ARCA", v?.Number, fields, path, sent == null ? null : string.Join(", ", sent), null, code, entry == null ? level == "Evento" ? "Evento declarado sin interpretación de error." : catalog.Context(code, scope) : $"{entry.Scope} · {entry.Description}", guide?.Cause, guide?.Recommendation, entry == null ? null : catalog.Source(entry.Page), "ARCA · XML", Kind: Diagnosis.Reported));
        }
    }
}
