using static SifenXml;
public static class SifenResponses
{
    public static void Read(XElement root, Report report, SifenCatalog catalog)
    {
        foreach (var n in root.Nodes("dCodRes", "dCodResLot", "dEstRes").Where(x => x.Parent != null))
        {
            var group = n.Parent!;
            if (n.Name.LocalName == "dEstRes" && group.Nodes("dCodRes", "dCodResLot").Any()) continue;
            var code = n.Name.LocalName == "dEstRes" ? "" : Short(n.Value.Trim());
            bool lot = n.Name.LocalName == "dCodResLot" || code is "0300" or "0301" or "0360" or "0361" or "0362" or "0363";
            var parent = group.AncestorsAndSelf().FirstOrDefault(a => a.Name.LocalName is "gResProcLot" or "gResProcLote" or "rProtDe" or "rProtDE" or "gResProcEV") ?? group.Parent ?? group;
            bool ev = parent.Name.LocalName == "gResProcEV" || code == "0600";
            string Near(string key) => Short(group.Read(key) is { Length: > 0 } s ? s : parent.Read(key));
            var identifiers = new[] { group, parent }.Distinct().SelectMany(e => e.Elements()).Where(n => n.Name.LocalName is "id" or "Id" or "dCDC" or "CDC").Select(n => Short(n.Value.Trim())).Distinct().ToList();
            var cdc = lot || ev || identifiers.Count != 1 ? "" : identifiers[0];
            var state = Near("dEstRes");
            var dates = group.AncestorsAndSelf().FirstOrDefault(a => a.Elements().Any(e => e.Name.LocalName == "dFecProc"))?.Elements().Where(e => e.Name.LocalName == "dFecProc").ToArray() ?? [];
            var date = dates is [{ HasElements: false } single] ? Short(single.Value.Trim()) : "";
            if (dates.Length > 1) report.Issues.Add(new("Advertencia", "Fecha de procesamiento repetida. No se atribuye vigencia.", "Fechas", Field: "dFecProc", Path: PathOf(dates[0]), Origin: "Control local"));
            var protocol = lot ? Near("dProtConsLote") : Near("dProtAut");
            var msg = group.Read(n.Name.LocalName == "dCodResLot" ? "dMsgResLot" : "dMsgRes");
            if (msg.Length > 2048) throw new InvalidDataException("Mensaje SIFEN demasiado largo.");
            var service = parent.Name.LocalName switch
            {
                _ when n.Name.LocalName == "dCodResLot" => code == "0300" ? "siRecepLoteDE" : "siResultLoteDE",
                "gResProcEV" => "siRecepEvento",
                "rProtDe" or "rProtDE" => "DE",
                "gResProcLot" or "gResProcLote" => "DE",
                _ => null
            };
            DateOnly? processed = SifenValidator.Time(date) is DateTime t ? DateOnly.FromDateTime(t) :
                DateTimeOffset.TryParseExact(date, "yyyy-MM-dd'T'HH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var stamp) ? DateOnly.FromDateTime(stamp.DateTime) : null;
            var entry = catalog.Lookup(code, service, processed);
            var version = group.AncestorsAndSelf().Select(a => a.Read("dVerFor")).FirstOrDefault(v => v != "");
            if (version is not (null or "150") || dates.Length > 1) entry = null;
            var outcome = (service != null && entry == null || version is not (null or "150")) ? (state != "" ? state : "Sin estado concluyente") : code switch
            {
                "0300" => "Lote recibido, sin autorización individual",
                "0361" => "Lote en procesamiento",
                "0362" => "Lote concluido, revisar cada DE",
                "0600" => "Evento registrado",
                _ when state != "" => state,
                "0260" => "Autorización informada",
                "0422" => "CDC encontrado",
                _ => entry?.Entry.Level == "Error" ? "Error informado" : "Sin estado concluyente"
            };
            if (state.Contains("rechaz", StringComparison.OrdinalIgnoreCase) && code is "0260" or "0600")
            {
                outcome = "Resultado contradictorio. Revisar estado y código.";
                report.Issues.Add(new("Advertencia", outcome, "Resultado", Path: PathOf(n), Cdc: cdc));
            }
            var scope = lot ? "Lote" : ev ? "Evento" : entry?.Entry.Scope ?? "Resultado";
            report.Sifen!.Results.Add(new(code, msg, state, cdc, protocol, date, scope, outcome));
            var level = state.Contains("rechaz", StringComparison.OrdinalIgnoreCase) ? "Error" : ev && code == "0600" ? "Evento" : state.Contains("observ", StringComparison.OrdinalIgnoreCase) ? "Observación" : entry?.Entry.Level ?? "Información";
            var fallback = dates.Length > 1 ? "Fecha de procesamiento ambigua. Sin selección de vigencia." : version is not (null or "150") ? "Versión sin soporte. Sin interpretación fiscal." : code == "" ? "Sin código" : catalog.Alternatives(code);
            report.Issues.Add(new(level, msg != "" ? msg : outcome, entry?.Entry.Category ?? scope, Field: entry?.Entry.Fields ?? n.Name.LocalName, Path: PathOf(n), Code: code, Description: entry?.Entry.Description ?? fallback, Cause: entry?.Guide.Cause, Recommendation: entry?.Guide.Recommendation, Source: entry?.Source, Origin: "SIFEN · XML", Cdc: cdc, Kind: Diagnosis.Reported));
            if (date != "" && !SifenValidator.Time(date).HasValue && !DateTimeOffset.TryParseExact(date, "yyyy-MM-dd'T'HH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _)) report.Issues.Add(new("Advertencia", "Fecha de procesamiento inválida.", "Fechas", Field: "dFecProc", Value: date, Cdc: cdc));
        }
        foreach (var ev in root.Nodes("rEve"))
        {
            var group = ev.Nodes("gGroupTiEvt").FirstOrDefault()?.Elements().FirstOrDefault();
            var kind = group?.Name.LocalName switch
            {
                "rGeVeCan" => "Cancelación",
                "rGeVeInu" => "Inutilización",
                "rGeVeConf" => "Conformidad",
                "rGeVeDisconf" => "Disconformidad",
                "rGeVeDescon" => "Desconocimiento",
                _ => group?.Name.LocalName ?? "Evento sin tipo"
            };
            var id = Short(group.Read("Id"));
            report.Issues.Add(new("Evento", kind + " · solicitud sin confirmación de registro.", "Eventos", Field: "gGroupTiEvt", Path: PathOf(ev), Value: Short(group.Read("mOtEve")), Source: catalog.Source(122), Origin: "SIFEN · XML", Cdc: id));
            if (ev.Read("dFecFirma") == "") report.Issues.Add(new("Advertencia", "Falta la fecha de firma del evento.", "Eventos", Path: PathOf(ev)));
            if (ev.Read("dVerFor") == "150" && group?.Name.LocalName == "rGeVeCan" && !SifenValidator.ValidId(id))
                report.Issues.Add(new("Error", "CDC de cancelación inválido.", "Eventos", Field: "Id", Path: PathOf(group), Value: id, Code: "4001", Source: catalog.Source(135), Origin: "Local"));
        }
        foreach (var date in root.Nodes("dFecFirma").Where(n => !n.Ancestors().Any(a => a.Name.LocalName == "DE")))
            if (!SifenValidator.Time(date.Value.Trim()).HasValue) report.Issues.Add(new("Advertencia", "Fecha de firma de evento inválida.", "Eventos", Path: PathOf(date)));
    }
}
