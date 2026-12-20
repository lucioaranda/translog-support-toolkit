using System.Globalization;
using System.Text.RegularExpressions;
public static class SiiXml
{
    public static XElement? Cl(this XElement? n, string key) => n?.Elements().FirstOrDefault(e => e.Name.LocalName == key);
    public static XElement[] Many(this XElement? n, string key) => n?.Elements().Where(e => e.Name.LocalName == key).ToArray() ?? [];
    public static Dictionary<string, string> Map(XElement? x) => x?.Descendants().Where(n => !n.HasElements && n.Value != "[oculto]").GroupBy(n => n.Name.LocalName).ToDictionary(g => g.Key, g => string.Join(" · ", g.Select(n => n.Value.Trim()))) ?? new();
    public static string PathOf(XElement? n) => "/" + string.Join("/", n?.AncestorsAndSelf().Reverse().Select(e => e.Name.LocalName + (e.Name.LocalName is "Detalle" or "Referencia" or "DTE" or "ImptoReten" or "DscRcgGlobal" or "REVISIONDTE" ? $"[{e.ElementsBeforeSelf(e.Name).Count() + 1}]" : "")) ?? []);
    public static decimal? Num(string s) => decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) && v is > -1000000000000000000m and < 1000000000000000000m ? v : null;
    public static decimal? Amount(this XElement? n, string key) => Num(n.Read(key));
    public static DateOnly? Date(string s) => DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
    public static string Rut(string s) => s.Trim().Replace(".", "").ToUpperInvariant();
    public static bool ValidRut(string s)
    {
        if (!Regex.IsMatch(s.Trim(), @"^(?:[0-9]{1,8}|[0-9]{1,2}(?:\.[0-9]{3}){1,2})-[0-9Kk]$")) return false;
        var r = Rut(s); int sum = 0;
        for (int i = 0; i < r.Length - 2; i++) sum += (r[^(3 + i)] - '0') * (2 + i % 6);
        return sum > 0 && "0K987654321"[sum % 11] == r[^1];
    }
    public static bool Folio(string s) => Regex.IsMatch(s, @"^[0-9]{1,10}$") && Num(s) > 0;
    public static string Key(string rut, string type, string folio) => $"{Rut(rut)} · {type} · {folio.TrimStart('0')}";
    public static XElement[] Bodies(XElement x) => x.Nodes("Documento", "Liquidacion", "Exportaciones").Where(n => n.Cl("Encabezado") != null || n.Parent?.Name.LocalName == "DTE").ToArray();
    public static string Key(XElement body)
    {
        var h = body.Cl("Encabezado"); var id = h.Cl("IdDoc");
        return Key(h.Cl("Emisor").Read("RUTEmisor"), id.Read("TipoDTE"), id.Read("Folio"));
    }
}
