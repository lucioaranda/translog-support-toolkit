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
            foreach (var note in source.Documents.Where(x => IsNote(x.Fields.Val("TipoCFE")) && x.Identity != "" && !matched.Contains(x.Identity)))
            {
                if (note.References.Count != 1 || note.References[0].Val("IndGlobal") == "1" || a[note.Identity].Count() + b[note.Identity].Count() != 1)
                {
                    rows.Add(new("Referencia " + note.Identity, first ? note.Identity : null, first ? null : note.Identity, "Revisión manual", "Nota sin referencia individual inequívoca. No se vincula automáticamente."));
                    continue;
                }
                var key = Identity(note.References[0], "NroCFERef", "TpoDocRef", note.Fields.Val("RUCEmisor"));
                if (key == "" || targets[key].Count() > 1)
                {
                    rows.Add(new("Referencia " + note.Identity, first ? note.Identity : key, first ? key : note.Identity, "Ambiguo", "Referencia incompleta o con múltiples destinos."));
                    continue;
                }
                if (!targets.Contains(key)) continue;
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
                    var same = l.GetValueOrDefault(k) == r.GetValueOrDefault(k) ||
                        DecimalFields.Contains(k) && Exact(l, k) is decimal amount && Exact(r, k) == amount;
                    var status = same ? "Igual" : note && k is "Tipo" or "TipoCFE" or "Nro" or "Serie" ? "Diferencia esperable" : note && k is "DocRecep" or "TpoMoneda" ? "Revisión manual" : !l.ContainsKey(k) ? "Adicional" : !r.ContainsKey(k) ? "Faltante" : "Diferente";
                    rows.Add(new(key + " " + prefix + k, l.GetValueOrDefault(k), r.GetValueOrDefault(k), status, same ? "Coinciden" : note ? "Revisar si el ajuste explica la diferencia." : "Verificar contra el XML enviado."));
                }
            }
            Fields(x.Fields, y.Fields, "");
            Groups(x.References, y.References, "Referencia", r => r.Val("IndGlobal") == "1" ? "" : Identity(r, "NroCFERef", "TpoDocRef", x.Fields.Val("RUCEmisor")));
            Groups(x.Items, y.Items, "Ítem", ItemKey);

            void Groups(List<Dictionary<string, string>> leftRows, List<Dictionary<string, string>> rightRows, string label, Func<Dictionary<string, string>, string> identify)
            {
                var leftGroups = leftRows.ToLookup(identify);
                var rightGroups = rightRows.ToLookup(identify);
                foreach (var id in leftGroups.Select(g => g.Key).Union(rightGroups.Select(g => g.Key)))
                {
                    var l = leftGroups[id].ToArray();
                    var r = rightGroups[id].ToArray();
                    var prefix = id == "" ? label + " " : $"{label} {id} ";
                    if (id != "" && l.Length <= 1 && r.Length <= 1)
                    {
                        Fields(l.SingleOrDefault() ?? [], r.SingleOrDefault() ?? [], prefix);
                        continue;
                    }
                    rows.Add(new(prefix.TrimEnd(), l.Length.ToString(), r.Length.ToString(), "Ambiguo", "Clave ausente, global o repetida. Se muestran ocurrencias sin emparejar."));
                    Unpaired(l, true);
                    Unpaired(r, false);

                    void Unpaired(Dictionary<string, string>[] group, bool first)
                    {
                        for (int i = 0; i < group.Length; i++)
                            foreach (var (field, value) in group[i])
                                rows.Add(new($"{prefix}[{i + 1}] {field}", first ? value : null, first ? null : value, "Revisión manual", "Sin correspondencia inequívoca."));
                    }
                }
            }
        }
    }

    static string ItemKey(Dictionary<string, string> item)
    {
        if (item.ContainsKey("CodItem[2]/Cod")) return "";
        if (item.TryGetValue("CodItem[1]/Cod", out var code))
        {
            var type = item.Val("CodItem[1]/TpoCod");
            return type == "" || code == "" ? "" : $"[{type.Length}:{type}] {code}";
        }
        var line = item.Val("NroLinDet");
        return line.Length is > 0 and <= 4 && line.All(char.IsAsciiDigit) && line.Any(c => c != '0') ? line : "";
    }

    // Lista cerrada del CFEType local. Los códigos, folios y textos conservan su representación.
    static readonly HashSet<string> DecimalFields = [
        "TpoCambio", "MntNoGrv", "MntExpoyAsim", "MntImpuestoPerc", "MntIVaenSusp",
        "MntNetoIvaTasaMin", "MntNetoIVATasaBasica", "MntNetoIVAOtra", "IVATasaMin",
        "IVATasaBasica", "MntIVATasaMin", "MntIVATasaBasica", "MntIVAOtra", "MntTotal",
        "MntTotRetenido", "MntTotCredFisc", "MontoNF", "MntPagar", "Cantidad", "PrecioUnitario",
        "DescuentoPct", "DescuentoMonto", "RecargoPct", "RecargoMnt", "MontoItem", "MntCFEref"
    ];

    static decimal? Exact(Dictionary<string, string> fields, string key)
    {
        // TryParse puede redondear mantisas extensas. Fuera de precisión, comparar literalmente.
        var text = fields.Val(key);
        var point = text.IndexOf('.');
        if (point >= 0) text = text.TrimEnd('0');
        if ((point >= 0 && text.Length - point > 29) || text.TrimStart('+', '-', '0').Count(char.IsAsciiDigit) > 28) return null;
        return fields.Num(key);
    }
    static ILookup<string, DgiDocument> Index(DgiReport data) => data.Documents.Concat(data.Results.Where(x => x.Val("Formato") == "ACKCFE" && x.ContainsKey("Estado")).Select(x => new DgiDocument("ACKCFE", Identity(x, "NroCFE"), x, [], []))).ToLookup(x => x.Identity);
}
