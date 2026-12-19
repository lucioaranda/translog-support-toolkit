public static class ArcaResponseValidator
{
    public static void Check(XElement root, Report report, ArcaCatalog catalog, Dictionary<XElement, ArcaVoucher> contexts)
    {
        foreach (var x in root.Nodes("Err", "Obs", "Evt", "Errors", "Observaciones", "Events"))
        {
            if (x.Child("Code") == null && x.Child("Msg") == null) continue;
            var level = x.Name.LocalName switch { "Err" or "Errors" => "Error", "Obs" or "Observaciones" => "Observación", _ => "Evento" };
            var code = x.Field("Code");
            var scope = x.Ancestors().Select(n => n.Name.LocalName).FirstOrDefault(n => n.StartsWith("FECAEA")) switch
            {
                null => "CAE",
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
            report.Issues.Add(new(level, x.Field("Msg"), entry?.Category ?? "Mensajes de ARCA", v?.Number, fields, path, sent == null ? null : string.Join(", ", sent), null, code, entry?.Description ?? "Sin información adicional en el catálogo para este mensaje.", guide?.Cause, guide?.Recommendation, entry == null ? null : catalog.Source(entry.Page), "ARCA · XML"));
        }
    }
}
