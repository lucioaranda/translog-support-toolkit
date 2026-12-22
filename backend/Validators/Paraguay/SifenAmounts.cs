using System.Globalization;
using static SifenXml;
public partial class SifenValidator
{
    public static decimal? Num(string? s) => s != null && Match(s, @"[0-9]{1,15}(\.[0-9]{1,8})?") && decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) ? v : null;
    static string Text(decimal n) => n.ToString("0.########", CultureInfo.InvariantCulture);
    decimal? N(string k) => Num(F(k));
    static decimal? Sum(IEnumerable<decimal?> values) => values.Aggregate((decimal?)0, (sum, value) => sum + value);
    void Skip(string key)
    {
        var reason = "Faltan operandos válidos para " + key + (item != null ? " · ítem " + item : "");
        if (doc.Skipped.Count < 100 && !doc.Skipped.Contains(reason)) doc.Skipped.Add(reason);
    }
    void Check(string key, string? value, decimal? expected, string? code = null, decimal tolerance = 0, int page = 105)
    {
        if (expected == null) { Skip(key); return; }
        var n = Num(value);
        if (tolerance == 0 && ((F("cMoneOpe") != "PYG" && SifenEnvelope.Currency.Contains(F("cMoneOpe"))) || expected.Value != decimal.Truncate(expected.Value) || n is { } number && number != decimal.Truncate(number))) tolerance = 0.5m;
        if (n == null || Math.Abs(n.Value - decimal.Round(expected.Value, 8, MidpointRounding.AwayFromZero)) > tolerance)
            Fail(key, value, Text(expected.Value), n != null ? code : null, page: page, kind: n == null ? Diagnosis.Field(value != null, value, Diagnosis.Format) : Diagnosis.Amount);
    }
    void Commercial()
    {
        var money = F("cMoneOpe");
        if (Type is "9" or "10") { doc.Skipped.Add("Solo estructura e identidad para boletas."); return; }
        var products = de.Nodes("gCamItem").ToList();
        category = "Productos y servicios";
        if (products.Count == 0) Fail("gCamItem", "", "detalle de productos o servicios", page: 86);
        if (Type == "7")
        {
            if (nodes.ContainsKey("gOpeCom")) Fail("gOpeCom", "", "omitir en remisión", "1201");
            if (nodes.ContainsKey("gTotSub")) Fail("gTotSub", "", "omitir en remisión", "2351");
        }
        else
        {
            if (!nodes.ContainsKey("gOpeCom")) Fail("gOpeCom", "", "datos comerciales", "1200");
            if (Type is "1" or "4") { Need("iTipTra", "1202"); Need("iTImp", "1204"); }
            if (F("iTImp") is "1" or "2" or "3" or "4" or "5")
            {
                var description = new[] { "IVA", "ISC", "Renta", "Ninguno", "IVA - Renta" }[F("iTImp")[0] - '1'];
                if (F("dDesTImp") != description) Fail("dDesTImp", F("dDesTImp"), description, "1205");
            }
            category = "Moneda";
            if (!SifenEnvelope.Currency.Contains(money)) Fail("cMoneOpe", money, "moneda del XSD 150", page: 67);
            else if (money == "PYG")
            {
                if (fields.ContainsKey("dCondTiCam")) Fail("dCondTiCam", F("dCondTiCam"), "omitir para PYG", "1208");
                if (fields.ContainsKey("dTiCam")) Fail("dTiCam", F("dTiCam"), "omitir para PYG", "1210");
                if (fields.ContainsKey("dTotalGs")) Fail("dTotalGs", F("dTotalGs"), "omitir para PYG", page: 106);
            }
            else
            {
                if (F("dCondTiCam") is not ("1" or "2")) Fail("dCondTiCam", F("dCondTiCam"), "1 global o 2 por ítem", "1207");
                if (F("dCondTiCam") == "1" && N("dTiCam") is not > 0) Fail("dTiCam", F("dTiCam"), "tipo de cambio positivo", F("dTiCam") == "" ? "1209" : null, page: 67);
                if (F("dCondTiCam") == "2" && fields.ContainsKey("dTiCam")) Fail("dTiCam", F("dTiCam"), "omitir para cambio por ítem", "1210");
                if (Type != "4") Need("dTotalGs", "2382");
            }
            Payments();
        }
        var modern = Issued >= new DateTime(2023, 6, 17);
        if (!modern) doc.Skipped.Add("NT 13 no aplicada sin emisión desde el 17/06/2023. Bases y subtotales históricos sin recalcular.");
        for (int i = 0; i < doc.Items.Count; i++)
        {
            item = i + 1; section = products[i];
            Product(doc.Items[i], modern);
        }
        item = null; section = null;
        if (Type == "7") { doc.Skipped.Add("Remisión · sin cálculo comercial."); return; }
        if (!nodes.ContainsKey("gTotSub")) { category = "Totales"; Fail("gTotSub", "", "grupo de totales", "2350"); return; }
        Totals(modern);
    }
    void Product(Dictionary<string, string> row, bool modern)
    {
        string V(string k) => row.GetValueOrDefault(k, "");
        decimal? M(string k) => Num(V(k));
        category = "Productos y servicios";
        foreach (var k in new[] { "dCodInt", "dDesProSer", "dDesUniMed" }) if (V(k) == "") Fail(k, "", "campo informado", page: 86);
        if (!SifenEnvelope.Units.Contains(V("cUniMed"))) Fail("cUniMed", V("cUniMed"), "unidad del XSD", page: 86);
        var qty = M("dCantProSer");
        if (qty is null or > 9999999999.99999999m) Fail("dCantProSer", V("dCantProSer"), "cantidad decimal de hasta 10 enteros y 8 decimales", page: 87);
        if (Type == "7")
        {
            if (section!.Nodes("gValorItem").Any()) Fail("gValorItem", "", "omitir en remisión", "1851");
            return;
        }
        if (!section!.Nodes("gValorItem").Any()) Fail("gValorItem", "", "precios y valores", "1850");
        var price = M("dPUniProSer"); var net = M("dTotOpeItem");
        if (price == null) Fail("dPUniProSer", V("dPUniProSer"), "precio decimal", page: 88);
        if (net == null) Fail("dTotOpeItem", V("dTotOpeItem"), "importe decimal", page: 90);
        Check("dTotBruOpeItem", V("dTotBruOpeItem"), qty * price, "1859");
        if (Type == "4") Check("dTotOpeItem", V("dTotOpeItem"), qty * price, "1853");
        else if (F("iTImp") is "1" or "3" or "4" or "5")
        {
            var rest = M("dDescItem") + M("dDescGloItem") + M("dAntPreUniIt") + M("dAntGloPreUniIt");
            Check("dTotOpeItem", V("dTotOpeItem"), (price - rest) * qty, "1853");
            if (M("dDescItem") > 0 && price > 0) Check("dPorcDesIt", V("dPorcDesIt"), M("dDescItem") * 100 / price, "1861", 0.8m);
            if (row.ContainsKey("dDescGloItem") && price > 0) Check("dPorcDescTotal", F("dPorcDescTotal"), M("dDescGloItem") * 100 / price, "1862", 0.8m);
        }
        if (F("dCondTiCam") == "2" && F("cMoneOpe") != "PYG")
        {
            if (M("dTiCamIt") is not > 0) Fail("dTiCamIt", V("dTiCamIt"), "cambio por ítem positivo", "1854");
            Check("dTotOpeGs", V("dTotOpeGs"), net * M("dTiCamIt"), "1858");
        }
        else if (row.ContainsKey("dTiCamIt")) Fail("dTiCamIt", V("dTiCamIt"), "omitir cambio por ítem", F("cMoneOpe") == "PYG" ? "1856" : "1855");
        category = "IVA";
        if (F("iTImp") is not ("1" or "5") || Type == "4")
        {
            if (row.ContainsKey("iAfecIVA")) Fail("iAfecIVA", V("iAfecIVA"), "revisar compatibilidad con el impuesto y el tipo", level: "Advertencia", page: 178);
            return;
        }
        var start = report.Issues.Count;
        var mode = V("iAfecIVA"); var prop = M("dPropIVA"); var rate = M("dTasaIVA");
        if (mode is not ("1" or "2" or "3" or "4")) { Fail("iAfecIVA", mode, "afectación 1 a 4", mode == "" ? "1900" : null, page: 91); return; }
        bool free = mode is "2" or "3";
        var name = mode switch { "1" => "Gravado IVA", "2" => "Exonerado (Art. 100 - Ley 6380/2019)", "3" => "Exento", _ => "Gravado parcial (Grav- Exento)" };
        if (modern && V("dDesAfecIVA") != name) Fail("dDesAfecIVA", V("dDesAfecIVA"), name, "1903");
        if (free && prop != 0 || mode == "1" && prop != 100 || mode == "4" && prop is not (> 0 and < 100))
            Fail("dPropIVA", V("dPropIVA"), free ? "0" : mode == "1" ? "100" : "mayor que 0 y menor que 100", free ? "1905" : mode == "1" ? "1904" : "1906");
        if (free ? rate != 0 : rate is not (5 or 10)) Fail("dTasaIVA", V("dTasaIVA"), free ? "0" : "5 o 10", free ? "1907" : "1908");
        if (prop == null || rate == null || prop > 100 || rate is not (0 or 5 or 10)) return;
        if (modern)
        {
            var divisor = 10000 + rate * prop;
            Check("dBasGravIVA", V("dBasGravIVA"), free ? 0 : 100 * net * prop / divisor, free ? "1909" : rate == 5 ? "1910" : "1911");
            Check("dBasExe", V("dBasExe"), mode == "4" ? 100 * net * (100 - prop) / divisor : 0, "1921");
        }
        Check("dLiqIVAItem", V("dLiqIVAItem"), free ? 0 : M("dBasGravIVA") * rate / 100, free ? "1912" : "1913");
        if (start == report.Issues.Count && modern && net != null && M("dBasGravIVA") != null) doc.Checks.Add($"IVA · ítem {item}, base y liquidación coincidentes.");
    }
    void Totals(bool modern)
    {
        category = "Totales";
        var rows = doc.Items;
        decimal? Total(string k) => rows.Count == 0 ? null : Sum(rows.Select(r => Num(r.GetValueOrDefault(k))));
        void Test(string k, decimal? want, string code)
        {
            if (!fields.ContainsKey(k) && want == 0 && k is "dSubExe" or "dSubExo" or "dSub5" or "dSub10" or "dIVA5" or "dIVA10" or "dBaseGrav5" or "dBaseGrav10") return;
            Check(k, F(k), want, code);
        }
        foreach (var k in "dTotOpe dRedon dTotGralOpe".Split()) if (N(k) == null) Fail(k, F(k), "importe decimal", page: 105);
        if (F("cMoneOpe") == "PYG" && N("dRedon") is > 0 && N("dTotOpe") is { } gross && decimal.Truncate(gross) == gross && gross % 50 != N("dRedon"))
            Fail("dRedon", F("dRedon"), Text(gross % 50) + " para bajar al múltiplo de 50", level: "Advertencia", page: 103);
        if (Type == "4")
        {
            Test("dTotOpe", Total("dTotOpeItem"), "2362");
            foreach (var key in "dSubExe dSubExo dSub5 dSub10 dIVA5 dIVA10 dTotIVA dBaseGrav5 dBaseGrav10 dTBasGraIVA dTotalGs dComi dIVAComi".Split())
                if (fields.ContainsKey(key)) Fail(key, F(key), "omitir en autofactura", page: 103);
        }
        else if (F("iTImp") is "1" or "3" or "4" or "5")
        {
            Test("dTotOpe", N("dSubExe") + N("dSubExo") + N("dSub5") + N("dSub10"), "2362");
            foreach (var (dest, k, code) in new[] { ("dTotDesc", "dDescItem", "2363"), ("dTotDescGlotem", "dDescGloItem", "2383"), ("dTotAntItem", "dAntPreUniIt", "2384"), ("dTotAnt", "dAntGloPreUniIt", "2387") })
                Test(dest, rows.Count == 0 ? null : Sum(rows.Select(r => Num(r.GetValueOrDefault(k)) * Num(r.GetValueOrDefault("dCantProSer")))), code);
            Test("dDescTotal", N("dTotDesc") + N("dTotDescGlotem"), "2364");
            Test("dAnticipo", N("dTotAntItem") + N("dTotAnt"), "2388");
            Test("dTotGralOpe", N("dTotOpe") - N("dRedon") + N("dComi"), "2365");
        }
        else doc.Skipped.Add("Sin fórmula de totales para este impuesto.");
        if (Type != "4" && F("cMoneOpe") != "PYG")
        {
            if (F("dCondTiCam") == "1") Test("dTotalGs", N("dTotGralOpe") * N("dTiCam"), "2385");
            if (F("dCondTiCam") == "2") Test("dTotalGs", Total("dTotOpeGs"), "2386");
        }
        if (F("iTImp") is not ("1" or "5") || Type == "4") return;
        Test("dTotIVA", N("dIVA5") + N("dIVA10") - N("dLiqTotIVA5") - N("dLiqTotIVA10") + N("dIVAComi"), "2371");
        Test("dTBasGraIVA", N("dBaseGrav5") + N("dBaseGrav10"), "2377");
        if (rows.Count == 0 || rows.Any(r => r.GetValueOrDefault("iAfecIVA") is not ("1" or "2" or "3" or "4") || Num(r.GetValueOrDefault("dTasaIVA")) is not (0 or 5 or 10))) { Skip("agrupación por tasa"); return; }
        if (modern)
        {
            Test("dSubExe", Sum(rows.Where(r => r["iAfecIVA"] is "3" or "4").Select(r => Num(r.GetValueOrDefault(r["iAfecIVA"] == "3" ? "dTotOpeItem" : "dBasExe")))), "2353");
            Test("dSubExo", Sum(rows.Where(r => r["iAfecIVA"] == "2").Select(r => Num(r.GetValueOrDefault("dTotOpeItem")))), "2355");
        }
        foreach (var rate in new[] { 5, 10 })
        {
            var group = rows.Where(r => Num(r["dTasaIVA"]) == rate).ToList();
            if (modern) Test("dSub" + rate, Sum(group.Select(r => r["iAfecIVA"] == "4" ? Num(r.GetValueOrDefault("dBasGravIVA")) + Num(r.GetValueOrDefault("dLiqIVAItem")) : Num(r.GetValueOrDefault("dTotOpeItem")))), rate == 5 ? "2357" : "2359");
            Test("dIVA" + rate, Sum(group.Select(r => Num(r.GetValueOrDefault("dLiqIVAItem")))), rate == 5 ? "2367" : "2369");
            Test("dBaseGrav" + rate, Sum(group.Select(r => Num(r.GetValueOrDefault("dBasGravIVA")))), rate == 5 ? "2373" : "2375");
        }
    }
}
