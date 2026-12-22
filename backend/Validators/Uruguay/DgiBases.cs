using static DgiXml;
using System.Globalization;
public static class DgiBases
{
    const string Source = "CFE 25.2 · A112–130, B4/B24, D2/D6/D7 · https://www.efactura.dgi.gub.uy/files/formato_cfe_v25-2-pdf?es";
    public static void Check(XElement body, XElement? total, Dictionary<string, string> fields, XElement[] items, string identity, Report report)
    {
        void Skip(string reason) => report.Issues.Add(new("Información", "Conciliación de bases incompleta. " + reason, "Bases", identity, "IndFact", PathOf(body), Source: Source, Origin: "Local · sin verificar", Kind: Diagnosis.Review));
        if (fields.Val("TipoCFE") is not ("101" or "102" or "103" or "111" or "112" or "113" or "121" or "122" or "123") || fields.Val("MntBruto") is not ("" or "1"))
        { Skip("Modalidad o tipo fuera del cálculo ordinario."); return; }
        if (body.UyChild("Encabezado").UyChild("IdDoc").UyChild("MntBruto") != null && fields.Val("MntBruto") == "" || total?.Elements().GroupBy(n => n.Name).Any(g => g.Count() > 1 && !g.First().HasElements) == true)
        { Skip("Modalidad vacía o totales repetidos."); return; }
        if (items.Length == 0 || total == null || body.Elements(body.Name.Namespace + "Detalle").Count() != 1)
        { Skip("Faltan totales o detalle único."); return; }
        var groups = new Dictionary<string, decimal>();
        var lines = new Dictionary<string, List<string>>();
        var changes = body.UyChild("DscRcgGlobal");
        var adjustments = changes?.Elements(body.Name.Namespace + "DRG_Item").ToArray() ?? [];
        if (changes != null && (adjustments.Length == 0 || adjustments.Length != changes.Elements().Count() || body.Elements(changes.Name).Count() != 1))
        { Skip("Ajustes globales ambiguos."); return; }
        foreach (var node in items.Concat(adjustments))
        {
            var adj = node.Name.LocalName == "DRG_Item";
            var row = Read(node);
            var indicator = row.Val(adj ? "IndFactDR" : "IndFact");
            var amount = row.Num(adj ? "ValorDR" : "MontoItem");
            if (indicator is not ("1" or "16" or "2" or "3" or "6" or "7" or "10") || amount is null or < 0 || adj && row.Val("TpoMovDR") is not ("D" or "R") ||
                node.Elements().Where(n => n.Name.LocalName is "IndFact" or "IndFactDR" or "MontoItem" or "ValorDR" or "TpoMovDR").GroupBy(n => n.Name).Any(g => g.Count() > 1))
            { Skip("Indicador, importe o ajuste sin asignación segura en " + PathOf(node)); return; }
            var key = indicator switch { "16" => "1", "7" => "6", _ => indicator };
            var sign = (indicator == "7" ? -1 : 1) * (adj && row.Val("TpoMovDR") == "D" ? -1 : 1);
            groups[key] = groups.GetValueOrDefault(key) + sign * amount.Value;
            if (!lines.ContainsKey(key)) lines[key] = [];
            lines[key].Add(adj ? row.Val("TpoMovDR") + row.Val("NroLinDR") : row.Val("NroLinDet"));
        }
        foreach (var (key, field, suffix) in new[] { ("1", "MntNoGrv", ""), ("2", "MntNetoIvaTasaMin", "Min"), ("3", "MntNetoIVATasaBasica", "Basica"), ("6", "MontoNF", ""), ("10", "MntExpoyAsim", "") })
        {
            var sum = groups.GetValueOrDefault(key);
            var rate = suffix == "" ? 0m : fields.Num("IVATasa" + suffix);
            bool gross = fields.Val("MntBruto") == "1" && suffix != "";
            if (sum != 0 && suffix != "" && rate is not (> 0 and <= 100) && gross)
            { Skip("Tasa ausente o inválida en " + field); continue; }
            var basis = gross && sum != 0 ? sum / (1 + rate!.Value / 100) : sum;
            var details = string.Join(", ", (lines.GetValueOrDefault(key) ?? []).Take(20));
            void Compare(string name, decimal expected, string formula)
            {
                if (expected == 0 && !fields.ContainsKey(name)) return;
                var value = fields.Num(name);
                var diff = value - expected;
                if (diff.HasValue && Math.Abs(diff.Value) <= 0.01m) return;
                var message = FormattableString.Invariant($"Diferencia en {name} · {fields.Val("TpoMoneda")} · declarado {fields.Val(name)}, reconstruido {expected:0.####}, diferencia {diff:0.####}. Grupo {key}, líneas/ajustes {details}. {formula}. Tolerancia técnica 0,01.");
                report.Issues.Add(new("Advertencia", message, "Bases", identity, name, PathOf(total) + "/" + name, fields.Val(name), expected.ToString("0.####", CultureInfo.InvariantCulture), Recommendation: "Revisar clasificación, precios y ajustes globales.", Source: Source, Origin: "Conciliación local orientativa", Kind: Diagnosis.Amount));
            }
            Compare(field, basis, gross ? "(Detalle − D + R) / (1 + tasa/100)" : "Detalle − D + R");
            if (sum != 0 && suffix != "" && rate is not (> 0 and <= 100)) Skip("IVA sin tasa válida en " + field);
            if (suffix != "" && rate is > 0 and <= 100) Compare("MntIVATasa" + suffix, basis * rate.Value / 100, "Base reconstruida × tasa / 100");
        }
    }
}
