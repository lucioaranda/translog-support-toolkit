using static SiiXml;
using System.Xml;
public partial class SiiValidator
{
    static readonly Dictionary<string, string> Types = new()
    {
        ["33"] = "Factura electrónica",
        ["34"] = "Factura exenta",
        ["39"] = "Boleta electrónica",
        ["41"] = "Boleta exenta",
        ["43"] = "Liquidación factura",
        ["46"] = "Factura de compra",
        ["52"] = "Guía de despacho",
        ["56"] = "Nota de débito",
        ["61"] = "Nota de crédito",
        ["110"] = "Factura de exportación",
        ["111"] = "Nota de débito de exportación",
        ["112"] = "Nota de crédito de exportación"
    };
    readonly XElement body;
    readonly XElement? h, id, tot, issuer, buyer;
    readonly XElement[] lines, refs, taxes;
    readonly string type, folio, rut;
    readonly bool export, ticket;
    readonly Report report;
    readonly SiiDocument doc;
    public SiiValidator(XElement body, Report report)
    {
        this.body = body; this.report = report;
        h = body.Cl("Encabezado"); id = h.Cl("IdDoc"); tot = h.Cl("Totales"); issuer = h.Cl("Emisor"); buyer = h.Cl("Receptor");
        type = id.Read("TipoDTE"); folio = id.Read("Folio"); rut = issuer.Read("RUTEmisor");
        export = type is "110" or "111" or "112"; ticket = type is "39" or "41";
        lines = body.Many("Detalle"); refs = body.Many("Referencia"); taxes = tot.Many("ImptoReten");
        var data = Map(h);
        foreach (var tag in new[] { "SubTotInfo", "DscRcgGlobal" })
        {
            int index = 0;
            foreach (var group in body.Many(tag))
            {
                index++;
                foreach (var (k, v) in Map(group)) data[$"{tag}[{index}] · {k}"] = v;
            }
        }
        data["Documento"] = Types.GetValueOrDefault(type, "Tipo sin catalogar");
        data["Moneda"] = tot.Read("TpoMoneda") is "" ? export ? "Sin informar" : "PESO CL" : tot.Read("TpoMoneda");
        data["Otra moneda"] = h.Cl("OtraMoneda").Read("TpoMoneda");
        data["Versión"] = (string?)body.Parent?.Attribute("version") ?? "Sin informar";
        if (body.Read("TmstFirma") != "") data["TmstFirma"] = body.Read("TmstFirma");
        doc = new(Key(body), type, data, lines.Select(Map).ToList(), refs.Select(Map).ToList(), taxes.Select(Map).ToList(), [], ["Padrón, autorización, disponibilidad de folios y estado en línea.", "Confianza, titularidad y revocación de certificados."]);
        report.Sii!.Documents.Add(doc);
    }
    int? item;
    void Flag(XElement? parent, string field, string message, string expected = "", string category = "Documento", bool review = false, string source = SiiCatalog.Format, string? kind = null)
    {
        var node = parent.Cl(field) ?? parent ?? body;
        var product = item is int i ? $"Ítem {i} {lines[i - 1].Cl("CdgItem").Read("VlrCodigo")} · " : "";
        report.Issues.Add(new(review ? "Advertencia" : "Error", product + message + (expected != "" ? " · esperado " + expected : ""), category, doc.Number, field, PathOf(parent ?? body) + "/" + field, parent.Read(field), expected, Recommendation: $"Revisar {field} y el dato de origen antes de firmar.", Source: source, Origin: $"Local · línea {((IXmlLineInfo)node).LineNumber}", Item: item, Kind: kind ?? (review ? Diagnosis.Warning : parent.Cl(field)?.HasElements == true ? Diagnosis.Invalid : Diagnosis.Field(parent.Cl(field) != null, parent.Read(field)))));
    }
    void Require(XElement? p, params string[] fields)
    {
        foreach (var f in fields) if (p.Read(f) == "") Flag(p, f, "Falta " + f);
    }
    void CheckRut(XElement? p, string f)
    {
        var s = p.Read(f);
        if (!ValidRut(s)) Flag(p, f, "RUT ausente o dígito verificador incorrecto", "cuerpo-DV", "RUT", kind: Diagnosis.Field(p.Cl(f) != null, s, Diagnosis.Format));
        else { doc.Checks.Add(f + " · módulo 11 correcto"); if (s != Rut(s)) Flag(p, f, "Normalizar RUT para el XSD", Rut(s), "RUT", true); }
    }
    public void Validate(bool duplicate)
    {
        if (!Types.ContainsKey(type)) Flag(id, "TipoDTE", "Tipo sin perfil local", review: true);
        if (!Folio(folio)) Flag(id, "Folio", "Folio inválido", "entero positivo de hasta 10 dígitos", "Folios", kind: Diagnosis.Field(id.Cl("Folio") != null, folio, Diagnosis.Format));
        else if (duplicate) Flag(id, "Folio", "Documento duplicado en el archivo", category: "Folios");
        else doc.Checks.Add("Folio · formato numérico");
        CheckRut(issuer, "RUTEmisor");
        if (ticket && buyer.Read("RUTRecep") == "0" && buyer.Read("CdgIntRecep") != "") doc.Skipped.Add("Boleta identificada con código interno. Revisar umbral en UF y perfil XSD.");
        else CheckRut(buyer, "RUTRecep");
        if (ticket)
        {
            if (id.Read("IndServicio") is not ("1" or "2" or "3" or "4")) Flag(id, "IndServicio", "Indicador de servicio de boleta inválido", "1 a 4", "Boletas");
            if (type == "41" && id.Cl("IndMntNeto") != null) Flag(id, "IndMntNeto", "Indicador neto en boleta exenta", category: "Boletas", source: SiiCatalog.BaseBoleta);
            if (Rut(buyer.Read("RUTRecep")) == "66666666-6") doc.Skipped.Add("RUT genérico. Revisar modalidad de servicio y umbral de 135 UF según período.");
        }
        if (export && Rut(buyer.Read("RUTRecep")) != "55555555-5") Flag(buyer, "RUTRecep", "Revisar receptor de exportación", "55555555-5", "Exportación", true);
        foreach (var act in issuer.Many("Acteco")) if (!System.Text.RegularExpressions.Regex.IsMatch(act.Value, @"^[0-9]{1,6}$")) Flag(issuer, "Acteco", "Revisar código de actividad", review: true);
        if (buyer.Read("CorreoRecep") is { Length: > 0 } mail && !System.Net.Mail.MailAddress.TryCreate(mail, out _)) Flag(buyer, "CorreoRecep", "Verificar formato del correo", review: true);
        if (!ticket && Types.ContainsKey(type))
        {
            Require(issuer, "RznSoc", "GiroEmis", "Acteco"); Require(buyer, "RznSocRecep");
        }
        foreach (var n in body.Nodes("RUTMandante", "RUTOtr", "RUTTrans", "RUTChofer", "RUTProvSW")) CheckRut(n.Parent, n.Name.LocalName);
        Require(id, "FchEmis");
        foreach (var n in body.Nodes("FchEmis", "FchVenc", "FchRef", "FchPago", "FchCancel", "FchInicio", "FchFinal", "FA"))
            if (!(n.Name.LocalName == "FchEmis" && n.Parent == id && id.Read("FchEmis") == "") && Date(n.Value) == null) Flag(n.Parent, n.Name.LocalName, "Fecha inexistente o mal formada", "AAAA-MM-DD", "Fechas", kind: Diagnosis.Field(true, n.Value, Diagnosis.Format));
        var date = Date(id.Read("FchEmis"));
        if (Date(id.Read("FchFinal")) < Date(id.Read("FchInicio"))) Flag(id, "FchFinal", "Período de facturación invertido", review: true, kind: Diagnosis.Conflict);
        if (Date(id.Read("FchVenc")) < date) Flag(id, "FchVenc", "Vencimiento anterior a emisión", category: "Pagos", review: true, kind: Diagnosis.Conflict);
        if (id.Read("FmaPago") is not ("" or "1" or "2" or "3")) Flag(id, "FmaPago", "Forma de pago fuera del XSD");
        if (type == "52" && id.Read("IndTraslado") is not ("1" or "2" or "3" or "4" or "5" or "6" or "7" or "8" or "9")) Flag(id, "IndTraslado", "Motivo de traslado ausente o incorrecto", "1 a 9", "Despacho");
        if (id.Read("TipoDespacho") is not ("" or "1" or "2" or "3")) Flag(id, "TipoDespacho", "Código de despacho incorrecto");
        References(date);
        Stamp(date);
        try { Amounts(date); Currency(); }
        catch (OverflowException) { doc.Skipped.Add("Cálculo fuera del rango decimal."); Flag(tot, "MntTotal", "Desbordamiento decimal en los operandos"); }
    }
    void References(DateOnly? date)
    {
        bool note = type is "56" or "61" or "111" or "112";
        if (note && refs.Length > 0 && refs.All(r => r.Read("CodRef") == "")) Flag(refs[0], "CodRef", "Nota sin código de referencia", "1, 2 o 3", "Notas");
        if (note && refs.Length == 0) Flag(body, "Referencia", "Nota sin documento de referencia", category: "Notas");
        var seen = new HashSet<string>(); int j = 0;
        foreach (var r in refs)
        {
            if (r.Amount("NroLinRef") != ++j) Flag(r, "NroLinRef", "Secuencia de referencias", j.ToString(), "Referencias");
            if (ticket) continue;
            Require(r, "TpoDocRef", "FolioRef", "FchRef");
            string t = r.Read("TpoDocRef"), f = r.Read("FolioRef"), c = r.Read("CodRef");
            var key = Key(r.Read("RUTOtr") is "" ? rut : r.Read("RUTOtr"), t, f);
            if (r.Read("IndGlobal") != "1")
            {
                if (Types.ContainsKey(t) && !Folio(f)) Flag(r, "FolioRef", "Folio de DTE inválido");
                if (key == doc.Number) Flag(r, "FolioRef", "El documento se referencia a sí mismo");
                if (!seen.Add(key)) Flag(r, "FolioRef", "Referencia duplicada", review: true);
            }
            if (Date(r.Read("FchRef")) > date) Flag(r, "FchRef", "Referencia posterior a la emisión", review: true);
            if (c is not ("" or "1" or "2" or "3")) Flag(r, "CodRef", "Código de referencia fuera del XSD", "1, 2 o 3");
            if (note && Types.ContainsKey(t) && export != (t is "110" or "111" or "112")) Flag(r, "TpoDocRef", "Revisar cruce nacional y exportación", review: true);
            doc.Links[j - 1]["Acción"] = c switch { "1" => "Anulación", "2" => "Corrección de texto", "3" => "Corrección de montos", _ => "Sin clasificar" };
        }
    }
    void Stamp(DateOnly? date)
    {
        var ted = body.Cl("TED"); var dd = ted.Cl("DD"); var caf = dd.Cl("CAF"); var da = caf.Cl("DA"); var range = da.Cl("RNG");
        doc.Skipped.Add("FRMA del CAF sin clave oficial de confianza.");
        if (dd == null) { Flag(body, "TED", "Falta TED/DD y no se pudo evaluar el CAF", category: "TED", source: SiiCatalog.Stamp); return; }
        if (dd.Cl("CAF")?.Attribute("version")?.Value != "1.0" || ted?.Attribute("version")?.Value != "1.0") doc.Skipped.Add("Versión TED o CAF distinta de 1.0 o sin informar.");
        foreach (var (k, v) in Map(dd)) doc.Data["TED · " + k] = v;
        void Match(XElement? x, string k, string v, string section)
        {
            if (v != "" && x.Read(k) != v) Flag(x, k, section + " inconsistente", v, section, false, SiiCatalog.Stamp);
        }
        Match(dd, "RE", rut, "TED"); Match(dd, "TD", type, "TED"); Match(dd, "F", folio, "TED"); Match(dd, "FE", id.Read("FchEmis"), "TED"); Match(dd, "RR", buyer.Read("RUTRecep"), "TED");
        if (dd.Amount("MNT") == null || dd.Amount("MNT") != tot.Amount("MntTotal")) Flag(dd, "MNT", "TED inconsistente", tot.Read("MntTotal"), "TED", export, SiiCatalog.Stamp);
        foreach (var (k, s) in new[] { ("RSR", buyer.Read("RznSocRecep")), ("IT1", lines.FirstOrDefault().Read("NmbItem")) })
            if (s != "" && dd.Read(k) != s[..Math.Min(s.Length, 40)]) Flag(dd, k, "Revisar texto y truncamiento TED", s[..Math.Min(s.Length, 40)], "TED", true, SiiCatalog.Stamp);
        Require(dd, "TSTED");
        if (!DateTime.TryParseExact(dd.Read("TSTED"), "yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var stamp)) Flag(dd, "TSTED", "Fecha y hora de timbre inválida", category: "TED");
        else if (DateOnly.FromDateTime(stamp) < date) Flag(dd, "TSTED", "Timbre anterior a emisión", review: true);
        if (da == null) { Flag(dd, "CAF", "Falta CAF/DA", category: "CAF", source: SiiCatalog.Stamp); return; }
        Require(da, "RS", "FA", "IDK");
        Match(da, "RE", rut, "CAF"); Match(da, "TD", type, "CAF");
        if (Date(da.Read("FA")) > date) Flag(da, "FA", "Autorización CAF posterior a emisión", category: "CAF", review: true);
        if (!Folio(range.Read("D")) || !Folio(range.Read("H")) || range.Amount("D") > range.Amount("H")) Flag(da, "RNG", "Rango CAF inválido", category: "CAF");
        else if (Folio(folio))
        {
            if (Num(folio) < range.Amount("D") || Num(folio) > range.Amount("H")) Flag(id, "Folio", "Folio fuera del rango CAF", range.Read("D") + "…" + range.Read("H"), "CAF");
            else doc.Checks.Add("Folio dentro del rango CAF informado. Autenticidad y autorización sin verificar.");
        }
    }
}
