using System.Globalization;
using System.Text.RegularExpressions;
using static SifenXml;

public partial class SifenValidator(SifenCatalog catalog, Report report, SifenDocument doc, XElement de)
{
    readonly Dictionary<string, string> fields = doc.Fields;
    readonly Dictionary<string, XElement> nodes = de.Descendants().GroupBy(n => n.Name.LocalName).ToDictionary(g => g.Key, g => g.First());
    string F(string key) => fields.GetValueOrDefault(key, "");
    string Type => F("iTiDE");
    DateTime? Issued => Time(F("dFeEmiDE"));
    static DateTime? Date(string s, string format = "yyyy-MM-dd") => DateTime.TryParseExact(s, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;
    public static DateTime? Time(string s) => Date(s, "yyyy-MM-dd'T'HH:mm:ss");
    static bool Match(string s, string pattern) => s.Length < 512 && Regex.IsMatch(s, @"\A(?:" + pattern + @")\z", RegexOptions.CultureInvariant);
    static bool Digits(string s, int length) => s.Length == length && s.All(char.IsAsciiDigit);
    string category = "Estructura XML";
    XElement? section;
    int? item;
    void Fail(string field, string? actual, string expected, string? code = null, string level = "Error", string? message = null, int page = 160, int source = 1, string? kind = null)
    {
        var e = catalog.Lookup(code);
        var node = section?.Nodes(field).FirstOrDefault() ?? section ?? nodes.GetValueOrDefault(field) ?? de;
        var path = PathOf(node) + (field == "DE/@Id" ? "/@Id" : node.Name.LocalName != field ? "/" + field : "");
        report.Issues.Add(new(level, message ?? $"{field} · se esperaba {expected}", category, doc.Number, field, path, Short(actual), expected, code, e?.Entry.Description, e?.Guide.Cause ?? "Dato ausente o incompatible con el resto del XML.", e?.Guide.Recommendation ?? $"Revisar {field} en el documento de origen.", e?.Source ?? catalog.Source(page, source), "Local · sin autorización", doc.Cdc, item,
            kind ?? (level != "Error" ? Diagnosis.Warning :
            code is "1320" or "1315" or "1316" or "1300" or "1311" or "1334" or "1303" or "1305" or "1103" ? Diagnosis.Conflict :
            actual == "" ? Diagnosis.Field(node.Name.LocalName == field, actual) : Diagnosis.Invalid)));
    }
    void Need(string field, string? code = null, int page = 160) { if (F(field) == "") Fail(field, "", "campo informado", code, page: page); }
    void Format(string k, string pattern, string expected, int page) { if (!Match(F(k), pattern)) Fail(k, F(k), expected, page: page, kind: Diagnosis.Field(fields.ContainsKey(k), F(k), Diagnosis.Format)); }
    public void Validate()
    {
        doc.Skipped.Add("Sin consultas a DNIT. Padrón, timbrado activo, duplicados externos, transmisión y autorización sin verificar.");
        if (doc.Version != "150")
        {
            if (doc.Version == "") foreach (var total in de.Nodes("gTotSub")) Arithmetic.Check(total, report, "Subtotales orientativos", "dTotOpe", "dSubExe dSubExo dSub5 dSub10");
            doc.Skipped.Add("Versión ausente o sin soporte. Sin reglas fiscales, firma, QR ni XSD.");
            Fail("dVerFor", doc.Version, "150", level: "Advertencia", message: doc.Skipped.Last(), kind: Diagnosis.Review);
            return;
        }
        if (de.Parent?.Annotation<SifenEnvelope>() is { } env) env.Apply(doc, report, catalog);
        else doc.Skipped.Add("Sin contenedor rDE comprobable para XSD, firma y QR.");
        var start = report.Issues.Count;
        Header(); Cdc();
        if (!Types.ContainsKey(Type)) { doc.Skipped.Add("Tipo fuera del XSD instalado. Se omiten reglas específicas."); return; }
        Parties(); Associations();
        try { Commercial(); } catch (OverflowException) { doc.Skipped.Add("Importes fuera del rango decimal."); Fail("Importes", null, "magnitudes dentro del rango decimal"); }
        if (report.Issues.Count == start) doc.Checks.Add("Sin diferencias en las reglas locales aplicables.");
    }
    void Header()
    {
        category = "Timbrado y numeración";
        if (!Types.TryGetValue(Type, out var name)) Fail("iTiDE", Type, "tipo definido en el XSD 150", page: 64);
        else if (name != F("dDesTiDE")) Fail("dDesTiDE", F("dDesTiDE"), name, "1100");
        Format("dNumTim", @"(?!0{8})[0-9]{8}", "8 dígitos, valor positivo", 65);
        Format("dEst", "[0-9]{3}", "3 dígitos", 65);
        Format("dPunExp", "[0-9]{3}", "3 dígitos", 65);
        Format("dNumDoc", @"(?!0{7})[0-9]{7}", "7 dígitos, valor positivo", 65);
        if (fields.ContainsKey("dSerieNum")) Format("dSerieNum", "[A-Z]{2}", "2 letras mayúsculas", 65);
        Format("iTipEmi", "[12]", "1 o 2", 64);
        if (!Digits(F("dCodSeg"), 9) || F("dCodSeg") == "000000000" || F("dCodSeg") == "00" + F("dNumDoc")) Fail("dCodSeg", "[oculto]", "9 dígitos positivos distintos del número de documento", page: 58);
        category = "Fechas";
        if (Issued == null) Fail("dFeEmiDE", F("dFeEmiDE"), "yyyy-MM-ddTHH:mm:ss", page: 66, kind: Diagnosis.Field(fields.ContainsKey("dFeEmiDE"), F("dFeEmiDE"), Diagnosis.Format));
        if (Time(F("dFecFirma")) is not { } signed) Fail("dFecFirma", F("dFecFirma"), "yyyy-MM-ddTHH:mm:ss", page: 63, kind: Diagnosis.Field(fields.ContainsKey("dFecFirma"), F("dFecFirma"), Diagnosis.Format));
        else if (signed < Issued) Fail("dFecFirma", F("dFecFirma"), "revisar cronología respecto de la emisión", level: "Advertencia", page: 63);
        if (Date(F("dFeIniT")) is not { } begin) Fail("dFeIniT", F("dFeIniT"), "yyyy-MM-dd", page: 65, kind: Diagnosis.Field(fields.ContainsKey("dFeIniT"), F("dFeIniT"), Diagnosis.Format));
        else if (Issued < begin) Fail("dFeEmiDE", F("dFeEmiDE"), "emisión desde " + F("dFeIniT"), "1103");
    }
    public static string Dv(string value)
    {
        var digits = string.Concat(value.Select(c => char.IsAsciiDigit(c) ? c.ToString() : ((int)c).ToString(CultureInfo.InvariantCulture)));
        int sum = 0;
        for (int i = 0; i < digits.Length; i++) sum += (digits[^(i + 1)] - '0') * (2 + i % 10);
        return (sum % 11 <= 1 ? 0 : 11 - sum % 11).ToString(CultureInfo.InvariantCulture);
    }
    public static bool ValidId(string s) => Match(s, "[0-9]{9}[0-9A-D][0-9]{34}") && Dv(s[..43]) == s[43..] && Date(s.Substring(25, 8), "yyyyMMdd") != null;
    void Cdc()
    {
        category = "CDC";
        var id = doc.Cdc;
        if (!Match(id, "[0-9]{9}[0-9A-D][0-9]{34}")) { Fail("DE/@Id", id, "44 posiciones del CDC v150", page: 57); return; }
        int offset = 0; var before = report.Issues.Count;
        foreach (var (k, len) in new[] { ("iTiDE", 2), ("dRucEm", 8), ("dDVEmi", 1), ("dEst", 3), ("dPunExp", 3), ("dNumDoc", 7), ("iTipCont", 1), ("dFeEmiDE", 8), ("iTipEmi", 1), ("dCodSeg", 9), ("dDVId", 1) })
        {
            string? want = k == "dFeEmiDE" ? Issued?.ToString("yyyyMMdd", CultureInfo.InvariantCulture) : F(k) == "" ? null : k is "dRucEm" or "iTiDE" ? F(k).PadLeft(len, '0') : F(k);
            var got = id.Substring(offset, len); offset += len;
            doc.Parts.Add(new(k, got, Short(want)));
            if (got != want) Fail(k, k == "dCodSeg" ? "[oculto]" : want, "segmento del CDC " + got, "1000");
        }
        if (Date(id.Substring(25, 8), "yyyyMMdd") == null) Fail("DE/@Id", id, "fecha de calendario válida", page: 57);
        var dv = Dv(id[..43]);
        if (id[43..] != dv || F("dDVId") != dv) Fail("dDVId", id[43..] + " / " + F("dDVId"), dv, "1003");
        if (before == report.Issues.Count) doc.Checks.Add("CDC · 11 segmentos coincidentes y módulo 11 correcto.");
    }
}
