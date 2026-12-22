using static DgiXml;
using System.Globalization;
using System.Text.RegularExpressions;
public static class DgiValidator
{
    public static int? Digit(string rut)
    {
        if (rut.Length != 12 || !rut.All(char.IsAsciiDigit) || rut.All(c => c == '0')) return null;
        int[] weights = [4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        return (11 - weights.Select((w, i) => w * (rut[i] - '0')).Sum() % 11) % 11;
    }
    public static DgiDocument Analyze(XElement doc, Report report, DgiCatalog catalog)
    {
        var body = doc.Elements().FirstOrDefault(x => x.Name.Namespace == doc.Name.Namespace && x.Name.LocalName is "eFact" or "eTck" or "eFact_Exp" or "eRem" or "eRem_Exp" or "eResg" or "eBoleta") ?? doc;
        var header = body.UyChild("Encabezado") ?? body;
        var id = header.UyChild("IdDoc") ?? header;
        var issuer = header.UyChild("Emisor");
        var receiver = header.UyChild("Receptor");
        var total = header.UyChild("Totales");
        var cae = body.UyChild("CAEData");
        var fields = Read(id, issuer, receiver, total, cae);
        if (body.UyChild("TmstFirma") is { HasElements: false } mark) fields["TmstFirma"] = mark.Value;
        string V(string key) => fields.Val(key);
        var type = V("TipoCFE");
        fields["Tipo"] = catalog.Types.GetValueOrDefault(type, "Tipo desconocido");
        fields["Versión"] = (string?)doc.Attribute("version") ?? "Sin declarar";
        var identity = Identity(fields);
        var items = body.UyChild("Detalle")?.Elements(body.Name.Namespace + "Item").ToArray() ?? [];
        var refs = body.UyChild("Referencia")?.Elements(body.Name.Namespace + "Referencia").Select(x => Read(x)).ToList() ?? [];
        void Flag(XElement? parent, string key, string category, string message, string expected = "", int? line = null, string? kind = null)
        {
            report.Issues.Add(new("Advertencia", message, category, identity, key, PathOf(parent ?? body) + "/" + key, Read(parent).Val(key), expected, Recommendation: "Contrastar " + key + " con el documento de origen antes de regenerar.", Source: DgiCatalog.Format, Item: line, Kind: kind ?? (parent.UyChild(key)?.HasElements == true ? Diagnosis.Review : Diagnosis.Field(parent.UyChild(key) != null, Read(parent).Val(key)))));
        }
        void Rut(XElement? parent, string key)
        {
            var rut = V(key);
            var digit = Digit(rut);
            if (digit == null) Flag(parent, key, "RUT", "RUT ausente o inválido", "12 dígitos", kind: Diagnosis.Field(parent.UyChild(key) != null, rut, Diagnosis.Format));
            else if (digit != rut[11] - '0') Flag(parent, key, "RUT", "Revisar dígito verificador del RUT (orientativo)", digit == 10 ? "Base incompatible" : "Dígito " + digit);
        }
        Rut(issuer, "RUCEmisor");
        if (V("RznSoc") == "") Flag(issuer, "RznSoc", "Emisor", "Falta razón social");
        if (V("TipoDocRecep") == "2")
        {
            if (V("CodPaisRecep") is not ("" or "UY")) Flag(receiver, "CodPaisRecep", "Receptor", "País incompatible con RUC uruguayo", "UY", kind: Diagnosis.Conflict);
            else Rut(receiver, "DocRecep");
        }
        if (V("TipoDocRecep") != "" && V("TipoDocRecep") is not ("1" or "2" or "3" or "4" or "5" or "6" or "7")) Flag(receiver, "TipoDocRecep", "Receptor", "Tipo de identificación desconocido");
        if (body.Name.LocalName is "eFact" or "eTck" or "eFact_Exp" or "eBoleta" && V("FmaPago") is not ("1" or "2")) Flag(id, "FmaPago", "Pago", "Forma de pago ausente o inválida", "1 contado o 2 crédito");
        if (body.Name.LocalName == "eFact_Exp" && V("ClauVenta") == "") Flag(id, "ClauVenta", "Exportación", "Revisar cláusula de venta");
        if (!catalog.Types.ContainsKey(type)) Flag(id, "TipoCFE", "Identificación", "Tipo de comprobante sin identificar");
        if (!Regex.IsMatch(V("Serie"), "^[A-Z1-9]?[A-Z]$")) Flag(id, "Serie", "Numeración", "Serie inválida", kind: Diagnosis.Field(id.UyChild("Serie") != null, V("Serie"), Diagnosis.Format));
        bool Positive(string key, int size) => V(key).Length > 0 && V(key).Length <= size && V(key).All(char.IsAsciiDigit) && fields.Num(key) > 0;
        if (!Positive("Nro", 7)) Flag(id, "Nro", "Numeración", "Número inválido", "1 a 9999999");
        DateOnly? Date(XElement? parent, string key)
        {
            if (DateOnly.TryParseExact(V(key), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) return date;
            Flag(parent, key, "Fechas", "Fecha ausente o inválida", "AAAA-MM-DD", kind: Diagnosis.Field(parent.UyChild(key) != null, V(key), Diagnosis.Format));
            return null;
        }
        var emitted = Date(id, "FchEmis");
        if (V("FchVenc") != "" && Date(id, "FchVenc") < emitted) Flag(id, "FchVenc", "Fechas", "Vencimiento anterior a emisión", kind: Diagnosis.Conflict);
        if (cae != null || type.StartsWith('1'))
        {
            foreach (var key in new[] { "CAE_ID", "DNro", "HNro" }) if (!Positive(key, key == "CAE_ID" ? 11 : 7)) Flag(cae, key, "CAE", "Autorización incompleta o valor inválido");
            if (fields.Num("DNro") > fields.Num("HNro")) Flag(cae, "DNro", "CAE", "Rango invertido", kind: Diagnosis.Conflict);
            else if (fields.Num("Nro") < fields.Num("DNro") || fields.Num("Nro") > fields.Num("HNro")) Flag(id, "Nro", "CAE", "Número fuera del rango declarado", V("DNro") + " a " + V("HNro"), kind: Diagnosis.Conflict);
            if (Date(cae, "FecVenc") < emitted) Flag(cae, "FecVenc", "CAE", "Emisión posterior al vencimiento declarado");
        }
        if (total != null && V("TpoMoneda") == "") Flag(total, "TpoMoneda", "Moneda", "Moneda ausente");
        if (type is "111" or "112" or "113" or "141" or "142" or "143" && receiver == null) Flag(header, "Receptor", "Receptor", "Revisar receptor ausente en e-Factura");
        if (V("TpoMoneda") != "" && !Regex.IsMatch(V("TpoMoneda"), "^[A-Z]{3}$")) Flag(total, "TpoMoneda", "Moneda", "Revisar código de moneda");
        if (V("TpoMoneda") is not ("" or "UYU") && fields.Num("TpoCambio") is null or <= 0) Flag(total, "TpoCambio", "Moneda", "Revisar tipo de cambio", "Mayor que cero");
        if (V("CantLinDet") != "" && fields.Num("CantLinDet") != items.Length) Flag(total, "CantLinDet", "Detalle", "Cantidad de líneas inconsistente", items.Length.ToString(), kind: Diagnosis.Conflict);
        if (items.Length > (type is "101" or "102" or "103" or "131" or "132" or "133" ? 700 : 200) && type.StartsWith('1')) Flag(total, "CantLinDet", "Detalle", "Exceso de líneas según A126");
        if (items.Length == 0) Flag(body, "Detalle", "Detalle", "Sin líneas de detalle");
        var lines = new HashSet<string>();
        foreach (var (item, index) in items.Select((x, i) => (x, i + 1)))
        {
            var row = Read(item);
            if (row.Val("NroLinDet") == "" || !lines.Add(row.Val("NroLinDet"))) Flag(item, "NroLinDet", "Detalle", "Línea ausente o repetida", "", index);
            foreach (var key in new[] { "DescuentoPct", "RecargoPct" }) if (row.ContainsKey(key) && row.Num(key) is null or < 0 or > 100) Flag(item, key, "Detalle", "Revisar porcentaje", "0 a 100", index);
            foreach (var tax in item.Elements(body.Name.Namespace + "RetencPercep"))
            {
                var t = Read(tax);
                if (t.Val("CodRet").Length is 0 or > 8) Flag(tax, "CodRet", "Retenciones", "Código ausente o demasiado largo", "", index);
                if (t.Num("MntSujetoaRet") is decimal amountBase && t.Num("Tasa") is decimal rateValue && rateValue is >= 0 and < 1000 && t.Num("ValRetPerc") is decimal retainedValue && Math.Abs(amountBase * rateValue / 100 - retainedValue) > 0.01m) Flag(tax, "ValRetPerc", "Retenciones", "Revisar base por tasa declarada (orientativo)", "", index, kind: Diagnosis.Amount);
            }
            if (row.Num("Cantidad") is decimal q && row.Num("PrecioUnitario") is decimal price && Math.Abs(q) <= 1e10m && Math.Abs(price) <= 1e15m)
            {
                if (new[] { "DescuentoMonto", "RecargoMnt" }.Any(k => row.ContainsKey(k) && row.Num(k) == null) || row.Num("DescuentoPct") > 0 && !row.ContainsKey("DescuentoMonto") || row.Num("RecargoPct") > 0 && !row.ContainsKey("RecargoMnt"))
                {
                    Flag(item, "MontoItem", "Detalle", "Importe sin comprobar por ajustes incompletos", "", index, kind: Diagnosis.Review);
                    continue;
                }
                var expected = q * price - (row.Num("DescuentoMonto") ?? 0) + (row.Num("RecargoMnt") ?? 0);
                if (row.Num("MontoItem") is decimal amount && Math.Abs(amount - expected) > 0.01m) Flag(item, "MontoItem", "Detalle", "Importe distinto de cantidad por precio con ajustes", expected.ToString(CultureInfo.InvariantCulture), index, kind: Diagnosis.Amount);
            }
        }
        void Check(string key, decimal expected, string category)
        {
            if (fields.Num(key) is not decimal actual) Flag(total, key, category, "Dato ausente o no numérico. Comprobación incompleta.", kind: Diagnosis.Field(total.UyChild(key) != null, V(key), Diagnosis.Format));
            else if (Math.Abs(actual - expected) > 0.01m) Flag(total, key, category, "Diferencia en " + key, expected.ToString(CultureInfo.InvariantCulture), kind: Diagnosis.Amount);
        }
        foreach (var (net, suffix, rate) in new[] { ("MntNetoIVATasaBasica", "Basica", 22), ("MntNetoIvaTasaMin", "Min", 10) })
        {
            var key = "IVATasa" + suffix;
            if (fields.Num(net) is not decimal basis || basis == 0) continue;
            if (emitted >= new DateOnly(2011, 10, 1)) Check(key, rate, "IVA");
            if (fields.Num(key) is decimal pct && pct is >= 0 and <= 100) Check("Mnt" + key, basis * pct / 100, "IVA");
        }
        DgiBases.Check(body, total, fields, items, identity, report);
        var components = "MntNoGrv MntExpoyAsim MntImpuestoPerc MntIVaenSusp MntNetoIvaTasaMin MntNetoIVATasaBasica MntNetoIVAOtra MntIVATasaMin MntIVATasaBasica MntIVAOtra".Split().Where(fields.ContainsKey).ToArray();
        bool incomplete = components.Any(k => fields.Num(k) == null) || new[] { ("MntNetoIVATasaBasica", "MntIVATasaBasica"), ("MntNetoIvaTasaMin", "MntIVATasaMin") }.Any(pair => (fields.Num(pair.Item1) > 0 && fields.Num(pair.Item2) == null) || (fields.Num(pair.Item2) > 0 && fields.Num(pair.Item1) == null));
        if (incomplete) report.Issues.Add(new("Información", "Total sin comprobar por operandos incompletos.", "Totales", identity, Kind: Diagnosis.Review));
        else if (components.Length > 0) Check("MntTotal", components.Sum(k => fields.Num(k)!.Value), "Totales");
        if (new[] { "MontoNF", "MntTotRetenido" }.All(k => !fields.ContainsKey(k) || fields.Num(k) != null) && fields.Num("MntTotal") is decimal sum && fields.ContainsKey("MntPagar") && type is not ("151" or "152" or "153" or "251" or "252" or "253"))
        {
            var payable = sum + (fields.Num("MontoNF") ?? 0) + (fields.Num("MntTotRetenido") ?? 0);
            if (payable >= 0 || fields.Num("MntPagar") != 0) Check("MntPagar", payable, "Totales");
        }
        var retained = total?.Elements(body.Name.Namespace + "RetencPercep").Select(x => Read(x)).ToArray() ?? [];
        if (retained.Any(x => x.Val("CodRet") == "" || x.Num("ValRetPerc") == null)) Flag(total, "RetencPercep", "Retenciones", "Faltan datos para sumar retenciones y créditos");
        else foreach (var group in retained.GroupBy(x => x.Val("CodRet").StartsWith("2181"))) Check(group.Key ? "MntTotCredFisc" : "MntTotRetenido", group.Sum(x => x.Num("ValRetPerc")!.Value), "Retenciones");
        if (IsNote(type) && refs.Count == 0) Flag(body, "Referencia", "Referencias", "Nota sin referencia individual o global");
        var seen = new HashSet<string>();
        foreach (var link in body.UyChild("Referencia")?.Elements(body.Name.Namespace + "Referencia") ?? [])
        {
            var r = Read(link);
            if (r.Val("IndGlobal") == "1") continue;
            var key = Identity(r, "NroCFERef", "TpoDocRef", V("RUCEmisor"));
            if (key == "") Flag(link, "NroCFERef", "Referencias", "Referencia individual incompleta");
            else if (key == identity || !seen.Add(key)) Flag(link, "NroCFERef", "Referencias", "Autorreferencia o referencia repetida");
            if (!catalog.Types.ContainsKey(r.Val("TpoDocRef"))) Flag(link, "TpoDocRef", "Referencias", "Tipo de referencia desconocido");
            if (r.ContainsKey("FechaCFEref") && (!DateOnly.TryParseExact(r.Val("FechaCFEref"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date > emitted)) Flag(link, "FechaCFEref", "Referencias", "Fecha inválida o posterior a la emisión");
        }
        return new(body.Name.LocalName, identity, fields, items.Select(ReadItem).ToList(), refs);
    }
}
