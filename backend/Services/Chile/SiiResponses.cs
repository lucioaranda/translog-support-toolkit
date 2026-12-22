using static SiiXml;
public static class SiiResponses
{
    public static void Read(XElement root, Report report, SiiCatalog catalog)
    {
        var results = report.Sii!.Results;
        foreach (var node in root.Nodes("RESP_HDR", "RECEPCIONDTE", "IDENTIFICACION", "SUBTOTAL", "REVISIONDTE", "RecepcionEnvio", "RecepcionDTE", "ResultadoDTE", "DocumentoRecibo", "RESP_BODY", "DETERRENVIO"))
        {
            var values = node.Elements().Where(n => !n.HasElements).GroupBy(n => n.Name.LocalName).ToDictionary(g => g.Key, g => string.Join(" · ", g.Select(n => n.Value.Trim())));
            string code = node.Read("ESTADO");
            if (node.Name.LocalName == "DETERRENVIO") values["DETERRENVIO"] = node.Value;

            var (scope, field, glosa) = node.Name.LocalName switch
            {
                "RecepcionEnvio" => ("Recepción de envío", "EstadoRecepEnv", "RecepEnvGlosa"),
                "RecepcionDTE" => ("Recepción DTE", "EstadoRecepDTE", "RecepDTEGlosa"),
                "ResultadoDTE" => ("Resultado comercial DTE", "EstadoDTE", "EstadoDTEGlosa"),
                "DocumentoRecibo" => ("Acuse de recibo", "", "Declaracion"),
                "RESP_HDR" => (node.Cl("GLOSA_ESTADO") != null || node.Ancestors().Any(a => a.Name.LocalName.Contains("EstDte", StringComparison.OrdinalIgnoreCase)) ? "QueryEstDte" : node.Ancestors().Any(a => a.Name.LocalName.Contains("EstUp", StringComparison.OrdinalIgnoreCase)) ? "QueryEstUp" : catalog.Query(code), "ESTADO", "GLOSA"),
                "REVISIONDTE" => ("Revisión individual", "ESTADO", "DETALLE"),
                "RECEPCIONDTE" => ("Recepción técnica", "STATUS", "GLOSA"),
                _ => ("Resultado del envío", "ESTADO", "GLOSA")
            };
            code = node.Read(field);
            var message = string.Join(" · ", new[] { node.Read(glosa), node.Read("GLOSA_ESTADO"), node.Read("GLOSA_ERR") }.Where(m => m != ""));
            if (node.Name.LocalName == "RECEPCIONDTE") message = string.Join(" · ", node.Cl("DETAIL").Many("ERROR").Select(n => n.Value));
            if (node.Name.LocalName == "REVISIONDTE") message = values.GetValueOrDefault("DETALLE", "");
            if (node.Name.LocalName == "DETERRENVIO") message = node.Value;
            foreach (var sub in new[] { "ERR_CODE", "SQL_CODE", "SRV_CODE" })
            {
                if (catalog.Find(scope + " · " + sub, node.Read(sub)) is { } extra)
                    report.Issues.Add(new(extra.Entry.Level, node.Read("GLOSA_ERR") is "" ? extra.Entry.Description : node.Read("GLOSA_ERR"), extra.Entry.Scope, Field: sub, Path: PathOf(node.Cl(sub)), Code: extra.Entry.Code, Description: extra.Entry.Description, Recommendation: extra.Guide.Recommendation, Source: extra.Source, Origin: scope, Kind: Diagnosis.Reported));
            }
            var item = catalog.Find(scope, code);
            if (node.Name.LocalName is "SUBTOTAL" or "RESP_BODY")
            {
                var keys = node.Name.LocalName == "SUBTOTAL" ? new[] { "INFORMADO", "ACEPTA", "RECHAZO", "REPARO" } : new[] { "INFORMADOS", "ACEPTADOS", "RECHAZADOS", "REPAROS" };
                if (keys.All(k => node.Many(k).Length == 1 && node.Amount(k) != null) && node.Amount(keys[0]) != keys.Skip(1).Sum(k => node.Amount(k)))
                    report.Issues.Add(new("Advertencia", "Revisar cantidades y posible solapamiento de reparos.", "Envío", Field: keys[0], Path: PathOf(node)));
            }
            values["Operación"] = scope;
            if (node.Name.LocalName == "REVISIONDTE" && code != "" && item == null)
                values["Estado informado"] = code;
            if (item != null) values["Descripción oficial"] = item.Entry.Description;
            var id = node.Ancestors().FirstOrDefault(a => a.Name.LocalName == "RESULTADO_ENVIO").Cl("IDENTIFICACION");
            if (id != null && node != id) { values["TRACKID"] = id.Read("TRACKID"); values["RUTEmisor"] = id.Read("RUTEMISOR"); }
            string issuer = values.GetValueOrDefault("RUTEmisor", ""), type = node.GetDirect("TipoDTE", "TIPODTE", "TipoDoc"), folio = node.GetDirect("Folio", "FOLIO");
            string? number = ValidRut(issuer) && Folio(folio) && type != "" ? Key(issuer, type, folio) : null;
            values.Remove("Documento");
            if (number != null) values["Documento"] = number;
            results.Add(values);
            var level = item?.Entry.Level ?? (scope == "Revisión individual" ? code.Trim().ToUpperInvariant() switch { "RECHAZADO" => "Error", "ACEPTADO CON REPAROS" => "Observación", _ => "Información" } : "Información");
            if (code != "" || message != "") report.Issues.Add(new(level, message != "" ? message : item?.Entry.Description ?? "Estado sin clasificación local", scope, number, field, PathOf(node.Cl(field) ?? node), Code: code, Description: item?.Entry.Description, Cause: item?.Guide.Cause, Recommendation: item?.Guide.Recommendation ?? "Revisar el mensaje original y el servicio.", Source: item?.Source, Origin: scope, Kind: Diagnosis.Reported));
        }
    }
    static string GetDirect(this XElement x, params string[] keys) => keys.Select(k => x.Read(k)).FirstOrDefault(s => s != "") ?? "";
}
