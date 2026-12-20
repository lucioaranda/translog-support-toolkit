using static SiiXml;
public record SiiFingerprint(string Value);
public static class SiiComparator
{
    static bool Note(SiiDocument d) => d.Type is "56" or "61" or "111" or "112";
    static bool Linked(SiiDocument bill, SiiDocument note)
    {
        if (Note(bill) || !Note(note) || !Valid(bill) || !Valid(note) || Rut(bill.Data["RUTEmisor"]) != Rut(note.Data["RUTEmisor"])) return false;
        var refs = note.Links.Where(r => r.GetValueOrDefault("IndGlobal") != "1" && r.ContainsKey("FolioRef")).ToArray();
        return refs.Length == 1 && Key(refs[0].GetValueOrDefault("RUTOtr", note.Data["RUTEmisor"]), refs[0].GetValueOrDefault("TpoDocRef", ""), refs[0]["FolioRef"]) == bill.Number;
    }
    static bool Valid(SiiDocument d) => ValidRut(d.Data.GetValueOrDefault("RUTEmisor", "")) && Folio(d.Data.GetValueOrDefault("Folio", "")) && d.Type != "";
    static Dictionary<string, string> Values(SiiDocument d)
    {
        var values = new Dictionary<string, string>(d.Data);
        void Group(string name, List<Dictionary<string, string>> rows, params string[] keys)
        {
            foreach (var g in rows.GroupBy(r => string.Join("/", keys.Select(k => r.GetValueOrDefault(k)))))
            {
                foreach (var field in g.SelectMany(r => r.Keys).Distinct())
                    values[name + " " + g.Key + "/" + field] = string.Join(" · ", g.Select(r => r.GetValueOrDefault(field, "—")).Order());
            }
        }
        Group("Producto", d.Items, "TpoCodigo", "VlrCodigo", "NmbItem"); Group("Impuesto", d.Taxes, "TipoImp"); Group("Referencia", d.Links, "TpoDocRef", "FolioRef");
        return values;
    }
    public static List<Row> Compare(Document a, Document b)
    {
        var left = a.Report.Sii!; var right = b.Report.Sii!;
        var rows = new List<Row>();
        if (left.Documents.Count == 0 || right.Documents.Count == 0)
        {
            bool inverse = left.Documents.Count == 0;
            var reply = inverse ? a.Report : b.Report;
            var docs = (inverse ? right : left).Documents;
            foreach (var result in reply.Sii!.Results)
            {
                var key = result.GetValueOrDefault("Documento");
                var matches = docs.Where(d => Valid(d) && d.Number == key).ToArray();
                var detail = string.Join(" · ", result.Select(p => p.Key + "=" + p.Value));
                bool linked = matches.Length == 1 && reply.Sii.Results.Count(r => r.GetValueOrDefault("Documento") == key) == 1;
                rows.Add(new("Respuesta SII", inverse ? detail : key, inverse ? key : detail, linked ? "Vinculado" : "Revisión manual", linked ? "Coincidencia por emisor, tipo y folio" : "Sin identificación inequívoca. Ver el diagnóstico de la respuesta."));
                if (!linked) continue;
                foreach (var issue in reply.Issues.Where(i => i.Number == key && i.Code != null))
                {
                    var sent = string.Join(" · ", new[] { "RUTEmisor", "RUTRecep", "TipoDTE", "Folio", "MntTotal" }.Select(k => k + "=" + matches[0].Data.GetValueOrDefault(k)));
                    rows.Add(new(issue.Field ?? "Estado", inverse ? issue.Message : sent, inverse ? sent : issue.Message, "Información", $"{issue.Code} · {issue.Description} {issue.Cause} {issue.Recommendation} {issue.Source}"));
                }
            }
            if (rows.Count == 0) rows.Add(new("Documento", null, null, "Revisión manual", "Sin pareja identificable."));
            return rows;
        }
        bool Pair(SiiDocument x, SiiDocument y) => Valid(x) && Valid(y) && (x.Number == y.Number || Linked(x, y) || Linked(y, x));
        var used = new HashSet<string>();
        foreach (var x in left.Documents)
        {
            if (used.Contains(x.Number) || right.Documents.Where(y => Pair(x, y)).ToArray() is not [var y] || left.Documents.Count(t => Pair(t, y)) != 1)
            {
                rows.Add(new("Documento", x.Number, null, "Revisión manual", "Referencia ausente o ambigua.")); continue;
            }
            used.Add(y.Number);
            bool note = x.Number != y.Number;
            rows.Add(new("Documento", x.Number, y.Number, "Vinculado", note ? "Nota vinculada por referencia" : "Emisor, tipo y folio coinciden"));
            var l = Values(x); var r = Values(y);
            foreach (var k in l.Keys.Union(r.Keys))
            {
                string? p = l.GetValueOrDefault(k), q = r.GetValueOrDefault(k);
                bool expected = note && k is not ("RUTEmisor" or "RUTRecep" or "Moneda" or "TpoCambio" or "Otra moneda");
                rows.Add(new(x.Number + " · " + k, p, q, p == q ? "Igual" : expected ? "Esperable" : p == null || q == null ? "Faltante" : "Diferente", expected ? "Revisar alcance de la nota y CodRef. Sin inferir saldo." : "Comparación de campos declarados"));
            }
        }
        foreach (var y in right.Documents.Where(d => !used.Contains(d.Number))) rows.Add(new("Documento", null, y.Number, "Revisión manual", "Sin pareja única"));
        foreach (var name in new[] { "Signature", "CAF", "TED" })
        {
            IEnumerable<string?> Parts(Document d) => d.Root.Nodes(name).Select(n => n.Annotation<SiiFingerprint>()?.Value).Order();
            if (!Parts(a).SequenceEqual(Parts(b))) rows.Add(new(name, null, null, "Revisión manual", "Contenido o presencia diferente. Revisar integridad en los originales."));
        }
        return rows.OrderBy(r => r.Status == "Igual").ToList();
    }
}
