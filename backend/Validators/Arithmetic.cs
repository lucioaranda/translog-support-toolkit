using System.Globalization;
public static class Arithmetic
{
    public static void Check(XElement item, Report report, string id, string total, string parts)
    {
        var values = new List<decimal>();
        foreach (var field in (total + " " + parts).Split(' '))
        {
            var raw = item.Get(field);
            if (raw == "") return;
            if (!decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) || n is > 1e24m or < -1e24m)
            {
                report.Issues.Add(new("Advertencia", $"{id}: importe no interpretable en {field}.")); return;
            }
            values.Add(n);
        }
        var sum = values.Skip(1).Sum();
        if (sum != values[0]) report.Issues.Add(new("Advertencia", $"{id}: {total} ({values[0]}) difiere de la suma de {parts} ({sum})."));
    }
}
