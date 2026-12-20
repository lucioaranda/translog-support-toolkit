using static DgiXml;
public static class DgiComparator
{
    public static List<Row> Compare(DgiReport left, DgiReport right)
    {
        List<Row> rows = [];
        var a = Index(left);
        var b = Index(right);
        var matched = new HashSet<string>();
        foreach (var key in a.Select(g => g.Key).Union(b.Select(g => g.Key)))
        {
            var x = a[key].ToList();
            var y = b[key].ToList();
            if (x.Count == 0 || y.Count == 0) continue;
            matched.Add(key);
            if (key == "" || x.Count != 1 || y.Count != 1)
            {
                rows.Add(new("Identidad " + key, x.Count.ToString(), y.Count.ToString(), "Ambiguo", "Sin asociación automática."));
                continue;
            }
            Pair(x[0], y[0], key, false);
        }
        Notes(left, b, true);
        Notes(right, a, false);
        foreach (var key in a.Select(g => g.Key).Union(b.Select(g => g.Key)).Except(matched))
            rows.Add(new("Identidad fiscal", a.Contains(key) ? key : null, b.Contains(key) ? key : null, key == "" ? "Revisión manual" : a.Contains(key) ? "Faltante" : "Adicional", "No hay contraparte inequívoca."));
        if (rows.Count == 0) rows.Add(new("Sin identidad individual", null, null, "Sin vínculo", "Consultar carátulas y comparación estructural."));
        return rows;
        void Notes(DgiReport source, ILookup<string, DgiDocument> targets, bool first)
        {
            foreach (var note in source.Documents.Where(x => x.Fields.Val("Tipo").StartsWith("Nota") && x.Identity != "" && !matched.Contains(x.Identity)))
            {
                if (note.References.Count != 1 || note.References[0].Val("IndGlobal") == "1" || a[note.Identity].Count() + b[note.Identity].Count() != 1) continue;
                var key = Identity(note.References[0], "NroCFERef", "TpoDocRef", note.Fields.Val("RUCEmisor"));
                if (key == "" || targets[key].Count() != 1) continue;
                var original = targets[key].Single();
                if (original.Kind == "ACKCFE") continue;
                matched.Add(key); matched.Add(note.Identity);
                Pair(first ? note : original, first ? original : note, key, true);
            }
        }
        void Pair(DgiDocument x, DgiDocument y, string key, bool note)
        {
            rows.Add(new("Identidad " + key, x.Identity, y.Identity, "Vinculado", note ? "Referencia explícita. Revisar alcance total o parcial." : "Coincidencia de emisor, tipo, serie y número."));
            if (x.Kind == "ACKCFE" || y.Kind == "ACKCFE")
            {
                rows.Add(new("Estado " + key, x.Fields.Val("Estado"), y.Fields.Val("Estado"), "Información", "Estado declarado en acuse, sin verificar autenticidad."));
                foreach (var field in x.Fields.Keys.Union(y.Fields.Keys).Where(k => k.StartsWith("Motivo "))) rows.Add(new(key + " " + field, x.Fields.GetValueOrDefault(field), y.Fields.GetValueOrDefault(field), "Información", "Motivo y glosa del acuse."));
                return;
            }
            void Fields(Dictionary<string, string> l, Dictionary<string, string> r, string prefix)
            {
                foreach (var k in l.Keys.Union(r.Keys))
                {
                    var same = l.GetValueOrDefault(k) == r.GetValueOrDefault(k);
                    var status = same ? "Igual" : note && k is "Tipo" or "TipoCFE" or "Nro" or "Serie" ? "Diferencia esperable" : note && k is "DocRecep" or "TpoMoneda" ? "Revisión manual" : !l.ContainsKey(k) ? "Adicional" : !r.ContainsKey(k) ? "Faltante" : "Diferente";
                    rows.Add(new(key + " " + prefix + k, l.GetValueOrDefault(k), r.GetValueOrDefault(k), status, same ? "Coinciden" : note ? "Revisar si el ajuste explica la diferencia." : "Verificar contra el XML enviado."));
                }
            }
            Fields(x.Fields, y.Fields, "");
            for (int i = 0; i < Math.Max(x.References.Count, y.References.Count); i++) Fields(x.References.ElementAtOrDefault(i) ?? [], y.References.ElementAtOrDefault(i) ?? [], $"Referencia {i + 1} ");
            for (int i = 0; i < Math.Max(x.Items.Count, y.Items.Count); i++) Fields(x.Items.ElementAtOrDefault(i) ?? [], y.Items.ElementAtOrDefault(i) ?? [], $"Ítem {i + 1} ");
        }
    }
    static ILookup<string, DgiDocument> Index(DgiReport data) => data.Documents.Concat(data.Results.Where(x => x.Val("Formato") == "ACKCFE" && x.ContainsKey("Estado")).Select(x => new DgiDocument("ACKCFE", Identity(x, "NroCFE"), x, [], []))).ToLookup(x => x.Identity);
}
