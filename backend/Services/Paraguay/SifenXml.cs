public static class SifenXml
{
    public static string Read(this XElement? e, string name) => e?.Elements().FirstOrDefault(c => c.Name.LocalName == name && !c.HasElements)?.Value.Trim() ?? "";
    public static string PathOf(XElement e) => "/" + string.Join("/", e.AncestorsAndSelf().Reverse().Select(n => n.Name.LocalName + (n.Name.LocalName is "DE" or "gCamItem" or "gCamDEAsoc" or "gResProc" or "rDE" or "gResProcLot" or "gResProcLote" or "gCuotas" or "gPaConEIni" or "rEve" ? $"[{n.ElementsBeforeSelf(n.Name).Count() + 1}]" : "")));
    public static Dictionary<string, string> Values(IEnumerable<XElement> nodes) => nodes.Where(n => !n.HasElements).GroupBy(n => n.Name.LocalName).ToDictionary(g => g.Key, g => g.First().Value.Trim());
    public static string Short(string? s) => s is { Length: > 256 } ? s[..256] + "…" : s ?? "";
    public static readonly Dictionary<string, string> Types = new() { ["1"] = "Factura electrónica", ["4"] = "Autofactura electrónica", ["5"] = "Nota de crédito electrónica", ["6"] = "Nota de débito electrónica", ["7"] = "Nota de remisión electrónica", ["9"] = "Boleta de venta electrónica", ["10"] = "Boleta resimple electrónica" };
    public static SifenDocument Parse(XElement de)
    {
        var header = Values(de.Descendants().Where(n => !n.Ancestors().TakeWhile(a => a != de).Any(a => a.Name.LocalName is "gCamItem" or "gCamDEAsoc" or "gCuotas" or "gPaConEIni" or "DE")));
        string F(string k) => header.GetValueOrDefault(k, "");
        var container = de.Parent?.Name.LocalName == "rDE" ? de.Parent : de;
        var version = container.Elements().Count(n => n.Name.LocalName == "dVerFor") == 1 ? container.Read("dVerFor") : "";
        var number = string.Join("-", new[] { F("dEst"), F("dPunExp"), F("dNumDoc") }.Where(s => s != ""));
        var items = de.Nodes("gCamItem").Where(x => x.Ancestors().First(n => n.Name.LocalName == "DE") == de).Select(x => Values(x.Descendants())).ToList();
        return new(Short(version), Types.GetValueOrDefault(F("iTiDE"), "Tipo sin confirmar"), Short(number), Short(de.Attribute("Id")?.Value), header, items, de.Elements().Where(n => n.Name.LocalName == "gCamDEAsoc").Select(n => Values(n.Elements())).ToList());
    }
}
