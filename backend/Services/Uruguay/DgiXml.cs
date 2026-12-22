using System.Globalization;
public static class DgiXml
{
    public static XElement? UyChild(this XElement? e, string key) => e?.Element(e.Name.Namespace + key);
    public static string PathOf(XElement e) => string.Join("/", e.AncestorsAndSelf().Reverse().Select(x => x.Name.LocalName));
    public static Dictionary<string, string> Read(params XElement?[] nodes)
    {
        var data = new Dictionary<string, string>();
        foreach (var parent in nodes) if (parent != null)
                foreach (var x in parent.Elements().Where(x => !x.HasElements && x.Name.Namespace == parent.Name.Namespace))
                {
                    var value = x.Value.Trim();
                    if (value.Length <= 512) data.TryAdd(x.Name.LocalName, value);
                }
        return data;
    }
    public static bool IsNote(string type) => type is ['1' or '2', >= '0' and <= '5', '2' or '3'];
    public static Dictionary<string, string> ReadItem(XElement item)
    {
        var fields = Read(item);
        if (item.Elements(item.Name.Namespace + "NroLinDet").Skip(1).Any()) fields.Remove("NroLinDet");
        var codes = item.Elements(item.Name.Namespace + "CodItem").ToArray();
        for (int i = 0; i < codes.Length; i++)
        {
            var code = Read(codes[i]);
            foreach (var name in new[] { "TpoCod", "Cod" })
                fields[$"CodItem[{i + 1}]/{name}"] = codes[i].Elements(item.Name.Namespace + name).Count() == 1 ? code.Val(name) : "";
        }
        return fields;
    }
    public static string Val(this Dictionary<string, string> fields, string key) => fields.GetValueOrDefault(key, "");
    public static decimal? Num(this Dictionary<string, string> fields, string key) => decimal.TryParse(fields.Val(key), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && n is >= -1e17m and <= 1e17m ? n : null;
    public static string Identity(Dictionary<string, string> fields, string number = "Nro", string type = "TipoCFE", string? issuer = null)
    {
        string[] parts = [issuer ?? fields.Val("RUCEmisor"), fields.Val(type), fields.Val("Serie"), fields.Val(number)];
        return parts.Any(s => s.Length is 0 or > 16 || !s.All(char.IsAsciiLetterOrDigit)) ? "" : string.Join("/", parts);
    }
}
