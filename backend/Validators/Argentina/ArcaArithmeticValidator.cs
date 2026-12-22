using System.Globalization;
public static class ArcaArithmeticValidator
{
    const string Category = "Importes e impuestos";
    public static void Check(ArcaDocument d)
    {
        decimal? Read(XElement node, string field, string path, string? negative = null)
        {
            if (node.Child(field) == null) return null;
            var raw = node.Field(field);
            if (!decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) || value is > 1e20m or < -1e20m)
            {
                d.Add("Advertencia", Category, field, "Importe no interpretable o fuera del rango técnico.", expected: "Decimal con punto", value: raw, parent: path, recommendation: "Corregir el formato del importe.", kind: raw == "" ? Diagnosis.Empty : Diagnosis.Format);
                return null;
            }
            if (value < 0) d.Add(negative == null ? "Advertencia" : "Error", Category, field, "Importe negativo. Revisar el signo.", negative, "≥ 0", raw, parent: path, origin: negative == null ? "Orientación" : "Regla documentada");
            return value;
        }
        var amounts = new Dictionary<string, decimal?>();
        string[] names = ["ImpTotConc", "ImpOpEx", "ImpNeto", "ImpTrib", "ImpIVA", "ImpTotal"];
        string?[] negativeCodes = ["10043", "10044", "10045", "10046", "10047", null];
        for (int i = 0; i < names.Length; i++) amounts[names[i]] = Read(d.Item, names[i], d.Voucher.Path, negativeCodes[i]);
        void Sum(string field, decimal?[] parts, int count, string code)
        {
            if (count == 0 || amounts[field] is not decimal declared || parts.Any(n => n == null)) return;
            decimal sum = parts.Sum()!.Value;
            bool ok = Math.Abs(sum - declared) <= Math.Max(.01m * count, Math.Abs(declared) * .0001m);
            d.Add(ok ? "Correcto" : "Advertencia", Category, field, ok ? $"{field} dentro del margen." : $"{field} difiere de la suma calculada ({sum}).", ok ? null : code, sum.ToString(CultureInfo.InvariantCulture), origin: "Aritmética", kind: ok ? null : Diagnosis.Amount);
        }
        bool c = d.Voucher.Type?.Group == "C";
        if (d.Type != 49) Sum("ImpTotal", c ? [amounts["ImpNeto"], amounts["ImpTrib"]] : names.Take(5).Select(n => amounts[n]).ToArray(), 1, "10048");
        void Detail(string container, string child, string field, string total, string code)
        {
            var items = d.Item.Children(container).SelectMany(x => x.Children(child)).ToArray();
            var values = items.Select((x, i) => Read(x, field, $"{d.Voucher.Path}/{container}/{child}[{i + 1}]")).ToArray();
            Sum(total, values, items.Length, code);
        }
        Detail("Tributos", "Tributo", "Importe", "ImpTrib", "10029");
        if (c) return;
        Detail("Iva", "AlicIva", "Importe", "ImpIVA", "10023");
        if (d.Type is not (2 or 3 or 7 or 8 or 52 or 53)) Detail("Iva", "AlicIva", "BaseImp", "ImpNeto", "10061");
    }
}
