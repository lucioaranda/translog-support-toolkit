using System.Globalization;
public static class ArcaXml
{
    public static IEnumerable<XElement> Children(this XElement x, string name) => x.Elements().Where(n => n.Name.LocalName == name);
    public static XElement? Child(this XElement x, string name) => x.Children(name).FirstOrDefault();
    public static string Field(this XElement? x, string name) => x?.Child(name) is { HasElements: false } node ? node.Value.Trim() : "";
    public static DateOnly? Date(string s) => DateOnly.TryParseExact(s, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    public static int Numeric(string s) => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : -1;
    public static string PathOf(XElement x) => string.Join("/", x.AncestorsAndSelf().Reverse().Select(n => n.Name.LocalName));
    public static Dictionary<string, string> SelectFields(this XElement x, string names) => names.Split(' ').Where(n => x.Child(n) != null).ToDictionary(n => n, n => x.Field(n));
}
public class ArcaDocument(ArcaCatalog catalog, Report report, XElement item, ArcaVoucher voucher)
{
    public ArcaCatalog Catalog => catalog;
    public XElement Item => item;
    public ArcaVoucher Voucher => voucher;
    public string Get(string name) => voucher.Fields.GetValueOrDefault(name, "");
    public DateOnly? Date => ArcaXml.Date(Get("CbteFch"));
    public int Type => ArcaXml.Numeric(Get("CbteTipo"));
    public void Add(string level, string category, string field, string message, string? code = null, string? expected = null, string? value = null, string? recommendation = null, string? parent = null, string? origin = null, string? kind = null)
    {
        var e = code == null ? null : catalog.Lookup(code);
        var guide = e == null ? null : catalog.Guide(e);
        var path = parent ?? voucher.Path;
        report.Issues.Add(new(level, $"Comprobante {voucher.Number} · {message}", category, voucher.Number, field, path + "/" + field, value ?? Get(field), expected, code, e?.Description, guide?.Cause, recommendation ?? guide?.Recommendation ?? (level == "Advertencia" ? "Comprobar el dato en el sistema de origen." : null), e == null ? null : catalog.Source(e.Page), origin ?? (e == null ? "Estructura" : "Regla documentada"), Kind: kind));
    }
}
