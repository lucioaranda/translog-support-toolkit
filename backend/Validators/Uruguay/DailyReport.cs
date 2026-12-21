using static DgiXml;
public static class DailyReport
{
    const string Source = "DGI · Reporte 13.2 C26–30 y C41–46 · https://www.efactura.dgi.gub.uy/files/formato_reporte_cfe_v13_2-pdf?es#page=19";
    // Enumeraciones TipoComp de ReporteDiarioCFE.xsd.
    static string? Expected(string group) => group switch
    {
        "Rsmn_Tck" => "101",
        "Rsmn_Tck_Nota_Credito" => "102",
        "Rsmn_Tck_Nota_Debito" => "103",
        "Rsmn_Tck_Cont" => "201",
        "Rsmn_Tck_Cont_Nota_Credito" => "202",
        "Rsmn_Tck_Cont_Nota_Debito" => "203",
        "Rsmn_Tck_CtaAj" => "131",
        "Rsmn_Tck_Nota_Credito_CtaAj" => "132",
        "Rsmn_Tck_Nota_Debito_CtaAj" => "133",
        "Rsmn_Tck_CtaAj_Cont" => "231",
        "Rsmn_Tck_CtaAj_Cont_Nota_Credito" => "232",
        "Rsmn_Tck_CtaAj_Cont_Nota_Debito" => "233",
        "Rsmn_Fac" => "111",
        "Rsmn_Fac_Nota_Credito" => "112",
        "Rsmn_Fac_Nota_Debito" => "113",
        "Rsmn_Fac_Cont" => "211",
        "Rsmn_Fac_Cont_Nota_Credito" => "212",
        "Rsmn_Fac_Cont_Nota_Debito" => "213",
        "Rsmn_Fac_CtaAj" => "141",
        "Rsmn_Fac_Nota_Credito_CtaAj" => "142",
        "Rsmn_Fac_Nota_Debito_CtaAj" => "143",
        "Rsmn_Fac_CtaAj_Cont" => "241",
        "Rsmn_Fac_CtaAj_Cont_Nota_Credito" => "242",
        "Rsmn_Fac_CtaAj_Cont_Nota_Debito" => "243",
        "Rsmn_Fac_Exp" => "121",
        "Rsmn_Fac_Exp_Nota_Credito" => "122",
        "Rsmn_Fac_Exp_Nota_Debito" => "123",
        "Rsmn_Fac_Exp_Cont" => "221",
        "Rsmn_Fac_Exp_Cont_Nota_Credito" => "222",
        "Rsmn_Fac_Exp_Cont_Nota_Debito" => "223",
        "Rsmn_Rem" => "181",
        "Rsmn_Rem_Cont" => "281",
        "Rsmn_Rem_Exp" => "124",
        "Rsmn_Rem_Exp_Cont" => "224",
        "Rsmn_Resg" => "182",
        "Rsmn_Resg_Cont" => "282",
        "Rsmn_Bol" => "151",
        "Rsmn_Bol_Nota_Credito" => "152",
        "Rsmn_Bol_Nota_Debito" => "153",
        "Rsmn_Bol_Cont" => "251",
        "Rsmn_Bol_Cont_Nota_Credito" => "252",
        "Rsmn_Bol_Cont_Nota_Debito" => "253",
        _ => null
    };
    record Interval(string Series, int Start, int End);
    public static void Check(XElement group, HashSet<string> seen, Report report)
    {
        var ns = group.Name.Namespace;
        var type = Read(group).Val("TipoComp");
        var expected = Expected(group.Name.LocalName);
        void Warn(XElement node, string field, string message, string? value = null, string? target = null) =>
            report.Issues.Add(new("Advertencia", message, "Reporte", type, field, PathOf(node) + "/" + field, value, target, Source: Source, Origin: "Conciliación local"));
        if (expected == null || type != expected || group.Elements(ns + "TipoComp").Count() != 1)
        { Warn(group, "TipoComp", "Tipo ausente, duplicado o incompatible con el resumen. Conciliación parcial.", type, expected); return; }
        if (!seen.Add(type)) Warn(group, "TipoComp", "Resumen duplicado. No se acumulan cantidades entre grupos.", type);
        if (group.Elements(ns + "RsmnData").ToArray() is not [var data])
        { Warn(group, "RsmnData", "Conciliación parcial. Se requiere un bloque de cantidades único."); return; }
        bool contingency = type.StartsWith('2');
        long? Count(string key, bool applicable)
        {
            var nodes = data.Elements(ns + key).ToArray();
            if (!applicable && nodes.Length == 0) return null;
            var raw = Read(data).Val(key);
            if (nodes.Length != 1 || raw.Length is 0 or > 10 || !raw.All(char.IsAsciiDigit))
            { Warn(data, key, "Conciliación parcial. Cantidad ausente, repetida o inválida.", raw, "Entero no negativo"); return null; }
            var n = long.Parse(raw, System.Globalization.CultureInfo.InvariantCulture);
            if (!applicable && n != 0) Warn(data, key, "Cantidad incompatible con la modalidad CFE/CFC.", raw, "0");
            return n;
        }
        var used = Count("CantDocsUtil", !contingency);
        var canceled = Count("CantDocsAnulados", !contingency);
        var issued = Count("CantDocsEmi", !contingency);
        Count("CantCFCEmi", contingency);
        if (contingency)
        {
            if (data.Nodes("RDU_Item", "RDA_Item").Any()) Warn(data, "RngDocsUtil", "No incluir CFC en rangos de CFE.");
            return;
        }
        if (used != null && canceled != null && issued != null && issued != used - canceled)
            Warn(data, "CantDocsEmi", "Emitidos distintos de utilizados menos anulados.", issued.ToString(), (used - canceled).ToString());
        List<Interval>? Ranges(string section, string item, string count, long? declared)
        {
            var ranges = new List<Interval>();
            if (data.Elements(ns + section).Skip(1).Any()) { Warn(data, section, "Tabla de rangos repetida. Conciliación parcial."); return null; }
            var nodes = data.Elements(ns + section).SelectMany(n => n.Elements(ns + item)).ToList();
            bool valid = true;
            if (nodes.Count == 0 && declared > 0) { Warn(data, section, "Conciliación parcial. Faltan rangos para la cantidad declarada.", declared.ToString()); return null; }
            foreach (var node in nodes)
            {
                var row = Read(node);
                var series = row.Val("Serie");
                if (series.Length is < 1 or > 2 || !series.All(char.IsAsciiLetterUpper) || node.Elements(ns + "Serie").Count() != 1)
                { Warn(node, "Serie", "Serie inválida. Conciliación parcial.", series, "A a ZZ"); valid = false; }
                int Number(string key)
                {
                    var raw = row.Val(key);
                    if (node.Elements(ns + key).Count() == 1 && raw.Length is > 0 and <= 7 && raw.All(char.IsAsciiDigit) && int.TryParse(raw, out int n) && n > 0) return n;
                    Warn(node, key, "Extremo inválido. Conciliación parcial.", raw, "1 a 9999999"); valid = false; return 0;
                }
                var start = Number("NroDesde"); var end = Number("NroHasta");
                if (end > 0 && start > end) { Warn(node, "NroHasta", "Rango invertido en reporte diario.", end.ToString(), ">= " + start); valid = false; }
                ranges.Add(new(series, start, end));
            }
            if (!valid) return null;
            var merged = new List<Interval>();
            foreach (var next in ranges.OrderBy(x => x.Series, StringComparer.Ordinal).ThenBy(x => x.Start))
            {
                if (merged.Count > 0 && merged[^1] is var last && last.Series == next.Series && next.Start <= last.End + 1)
                {
                    if (next.Start <= last.End) { Warn(data, section, "Rangos duplicados o superpuestos. Suma no verificable.", next.Series + " " + next.Start); valid = false; }
                    merged[^1] = last with { End = Math.Max(last.End, next.End) };
                }
                else merged.Add(next);
            }
            if (!valid) return null;
            long sum = merged.Sum(x => (long)x.End - x.Start + 1);
            if (declared != null && sum != declared) Warn(data, count, "Cantidad distinta de la suma de rangos inclusivos (hasta − desde + 1).", declared.ToString(), sum.ToString());
            return merged;
        }
        var all = Ranges("RngDocsUtil", "RDU_Item", "CantDocsUtil", used);
        var voids = Ranges("RngDocsAnulados", "RDA_Item", "CantDocsAnulados", canceled);
        if (all == null || voids == null || all.Count == 0 && used == null) return;
        int index = 0;
        foreach (var v in voids)
        {
            while (index < all.Count && (string.CompareOrdinal(all[index].Series, v.Series) < 0 || all[index].Series == v.Series && all[index].End < v.Start)) index++;
            if (index == all.Count || all[index].Series != v.Series || all[index].Start > v.Start || all[index].End < v.End)
                Warn(data, "RngDocsAnulados", "Rango anulado fuera de los utilizados declarados.", $"{v.Series} {v.Start}–{v.End}");
        }
    }
}
