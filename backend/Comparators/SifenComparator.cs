using static SifenValidator;
public static class SifenComparator
{
    static string? Get(this SifenDocument d, string field) => d.Fields.GetValueOrDefault(field);
    static bool Note(SifenDocument d) => d.Get("iTiDE") is "5" or "6";
    static bool Unique(List<SifenDocument> list, string id) => ValidId(id) && list.Count(d => d.Cdc == id) == 1;
    public static List<Row> Compare(Report a, Report b)
    {
        var rows = new List<Row>();
        var left = a.Sifen!.Documents; var right = b.Sifen!.Documents;
        void Review(string label, string? x, string? y, string reason) => rows.Add(new(label, x, y, "Revisar", reason));
        void Responses(Report data, List<SifenDocument> docs, bool flip)
        {
            foreach (var r in data.Sifen!.Results)
            {
                if (docs.Count == 0) continue;
                var label = $"Respuesta {r.Code} · {r.Cdc}";
                if (!Unique(docs, r.Cdc)) { Review(label, null, null, "Sin CDC único. No se atribuye el resultado a un DE."); continue; }
                var d = docs.Single(x => x.Cdc == r.Cdc);
                var issue = data.Issues.FirstOrDefault(i => i.Kind == Diagnosis.Reported && i.Cdc == r.Cdc && i.Code == r.Code);
                var sent = new List<string>();
                foreach (var k in issue?.Field?.Split(' ') ?? [])
                {
                    if (d.Get(k) is { } val) sent.Add($"{k}={SifenXml.Short(val)}");
                    foreach (var (entry, index) in d.Items.Concat(d.Links).Select((x, i) => (x, i + 1)))
                        if (sent.Count < 25 && entry.TryGetValue(k, out var value)) sent.Add($"{k}[{index}]={SifenXml.Short(value)}");
                }
                var values = sent.Count == 0 ? d.Cdc : string.Join(", ", sent);
                var result = r.Outcome + " · " + r.Message;
                rows.Add(new(label, flip ? result : values, flip ? values : result, "Vinculado", $"DE {d.Number} · {issue?.Description} {issue?.Cause} {issue?.Recommendation} {issue?.Source}"));
            }
        }
        Responses(a, right, true); Responses(b, left, false);
        if (left.Count == 0 || right.Count == 0) return rows;
        var paired = new HashSet<SifenDocument>();
        void Pair(SifenDocument x, SifenDocument y, bool note, bool flip)
        {
            paired.Add(x); paired.Add(y);
            var label = $"{x.Number} / {y.Number} · ";
            void Add(string k, string? u, string? v, string? reason = null, bool expected = false)
            {
                if (rows.Count >= 15000) throw new InvalidDataException("Demasiadas filas fiscales. Separar el lote.");
                bool same = u == v || Numeric(k.Split('/').Last()) && Num(u) is { } nx && Num(v) == nx;
                var state = string.IsNullOrEmpty(u) || string.IsNullOrEmpty(v) ? "Faltante" : same ? "Igual" : reason != null ? "Incompatibilidad" : expected ? "Esperable" : "Diferente";
                rows.Add(new(label + k, flip ? v : u, flip ? u : v, state, state switch
                {
                    "Igual" => "Coinciden",
                    "Faltante" => "Faltan datos para comparar.",
                    "Esperable" => "La nota puede ser parcial o ajustar importes.",
                    "Incompatibilidad" => reason!,
                    _ => "Diferencia fiscal para revisar."
                }));
            }
            if (note)
            {
                if (Time(y.Get("dFeEmiDE") ?? "") < Time(x.Get("dFeEmiDE") ?? ""))
                    Review(label + "Cronología", flip ? y.Get("dFeEmiDE") : x.Get("dFeEmiDE"), flip ? x.Get("dFeEmiDE") : y.Get("dFeEmiDE"), "La nota es anterior a la factura. Revisar emisión.");

                Add("CDC asociado", x.Cdc, y.Links.Single(l => l.GetValueOrDefault("iTipDocAso") == "1" && l.GetValueOrDefault("dCdCDERef") == x.Cdc)["dCdCDERef"]);
                if (y.Get("iTiDE") == "5" && y.Links.Count == 1 && x.Get("cMoneOpe") == y.Get("cMoneOpe") && Num(y.Get("dTotGralOpe")) > Num(x.Get("dTotGralOpe")))
                    Review(label + "Saldo", (flip ? y : x).Get("dTotGralOpe"), (flip ? x : y).Get("dTotGralOpe"), "2417 · La nota supera la factura. Saldo previo sin verificar.");
            }
            else Add("CDC", x.Cdc, y.Cdc);
            var reference = y.Links.FirstOrDefault(l => l.GetValueOrDefault("iTipDocAso") == "1" && l.GetValueOrDefault("dCdCDERef") == x.Cdc);
            var identified = x.Get("iNatRec") == y.Get("iNatRec") && (x.Get("iNatRec") == "1" && x.Get("dRucRec") != null && y.Get("dRucRec") != null || x.Get("iNatRec") == "2" && x.Get("iTipIDRec") is not (null or "5") && x.Get("iTipIDRec") == y.Get("iTipIDRec"));
            foreach (var k in x.Fields.Keys.Union(y.Fields.Keys))
            {
                if (k is "dFecFirma" or "dCodSeg" or "dSisFact") continue;
                var expected = note && k is not ("dRucEm" or "dDVEmi" or "dRucRec" or "dDVRec" or "dNomRec" or "iNatRec" or "iTipIDRec" or "dNumIDRec" or "cMoneOpe" or "dTiCam");
                string? reason = note ? k switch
                {
                    "dRucEm" when reference?.GetValueOrDefault("dRucFus") != x.Get(k) => "2439 · Verificar emisor y fusión de RUC.",
                    "dRucRec" or "dNumIDRec" when identified && ((k == "dRucRec" && x.Get("iNatRec") == "1") || (k == "dNumIDRec" && x.Get("iNatRec") == "2")) => "2441 · Receptor distinto en la referencia electrónica. Verificar nominaciones.",
                    "cMoneOpe" => "2438 · La moneda de la nota debe coincidir con la factura.",
                    _ => null
                } : null;
                Add(k, x.Get(k), y.Get(k), reason, expected);
            }
            void CompareGroups(List<Dictionary<string, string>> one, List<Dictionary<string, string>> two, string key)
            {
                string Key(Dictionary<string, string> g) => g.GetValueOrDefault(key) ?? g.GetValueOrDefault("dNumDocAso") ?? "";
                var l = one.ToLookup(Key); var r = two.ToLookup(Key);
                foreach (var id in l.Select(g => g.Key).Union(r.Select(g => g.Key)))
                {
                    var prefix = $"{key} {SifenXml.Short(id)}";
                    if (id == "" || l[id].Count() > 1 || r[id].Count() > 1) { Review(label + prefix, null, null, "Clave ausente o repetida. Sin cruce por posición."); continue; }
                    var first = l[id].FirstOrDefault(); var second = r[id].FirstOrDefault();
                    if (first == null || second == null) { Review(label + prefix, first == null ? null : id, second == null ? null : id, note ? "Puede ser un ajuste parcial." : "Solo en un documento."); continue; }
                    foreach (var k in first.Keys.Union(second.Keys)) Add(prefix + "/" + k, first.GetValueOrDefault(k), second.GetValueOrDefault(k), expected: note);
                }
            }
            CompareGroups(x.Items, y.Items, "dCodInt");
            if (!note) CompareGroups(x.Links, y.Links, "dCdCDERef");
        }
        foreach (var d in left.Where(d => Unique(left, d.Cdc) && Unique(right, d.Cdc))) Pair(d, right.Single(r => r.Cdc == d.Cdc), false, false);
        void Notes(List<SifenDocument> notes, List<SifenDocument> invoices, bool flip)
        {
            foreach (var n in notes.Where(n => Note(n) && !paired.Contains(n)))
            {
                var links = n.Links.Where(l => l.GetValueOrDefault("iTipDocAso") == "1").ToLookup(l => l.GetValueOrDefault("dCdCDERef") ?? "");
                foreach (var link in links)
                {
                    var id = link.Key;
                    if (link.Count() != 1 || !Unique(invoices, id) || !Unique(notes, n.Cdc) || invoices.Single(x => x.Cdc == id).Get("iTiDE") != "1")
                    {
                        Review("CDC asociado · " + n.Number, flip ? id : null, flip ? null : id, "Sin factura única para la referencia. No se atribuye 2441."); continue;
                    }
                    var invoice = invoices.Single(x => x.Cdc == id);
                    if (invoice.Version != "150" || n.Version != "150" || !id.StartsWith("01") || !n.Cdc.StartsWith("0" + n.Get("iTiDE"))) { Review("CDC asociado", null, null, "Verificar versión o tipo de documento frente al CDC."); continue; }
                    Pair(invoice, n, true, flip);
                }
            }
        }
        Notes(left, right, true); Notes(right, left, false);
        if (left.Count == 1 && right.Count == 1 && paired.Count == 0 && Note(left[0]) == Note(right[0])) Pair(left[0], right[0], false, false);
        foreach (var d in left.Concat(right).Where(d => !paired.Contains(d))) Review("Documento " + d.Number, left.Contains(d) ? d.Cdc : null, right.Contains(d) ? d.Cdc : null, "Sin pareja única. Revisar identificación o referencias.");
        return rows.OrderBy(r => r.Status == "Igual").ThenBy(r => r.Status == "Esperable").ToList();
    }
    static bool Numeric(string key) => key.StartsWith("dTot") || key.StartsWith("dSub") || key.StartsWith("dBase") || key is "dCantProSer" or "dPUniProSer" or "dLiqIVAItem" or "dBasGravIVA" or "dTiCam" or "dDescItem" or "dTasaIVA";
}
