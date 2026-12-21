using static SifenXml;
public partial class SifenValidator
{
    void Ruc(string key, string check, string code)
    {
        var s = F(key);
        if (!Match(s, "[1-9][0-9]{1,6}[0-9A-D]")) Fail(key, s, "RUC de 3 a 8 posiciones sin DV", page: 69);
        else if (F(check) != Dv(s)) Fail(check, F(check), Dv(s), code);
        else doc.Checks.Add(key + " · módulo 11 correcto.");
    }
    void Parties()
    {
        category = "Emisor";
        Ruc("dRucEm", "dDVEmi", "1253");
        Format("iTipCont", "[12]", "1 o 2", 69);
        foreach (var k in "dNomEmi dDirEmi cDepEmi cCiuEmi dTelEmi dEmailE cActEco dDesActEco".Split()) Need(k, page: 69);
        foreach (var a in de.Nodes("gActEco"))
        {
            section = a;
            if (!Match(a.Read("cActEco"), "[A-Z0-9]{1,8}")) Fail("cActEco", a.Read("cActEco"), "1 a 8 caracteres alfanuméricos en mayúsculas", page: 70);
            if (a.Read("dDesActEco") == "") Fail("dDesActEco", "", "descripción de actividad", page: 70);
        }
        section = null;
        category = "Receptor";
        if (de.Nodes("gDatRec").FirstOrDefault() is { } recipient)
        {
            var code = recipient.Read("cDisRec");
            var description = recipient.Read("dDesDisRec");
            var hasCode = recipient.Elements().Any(x => x.Name.LocalName == "cDisRec");
            var hasName = recipient.Elements().Any(x => x.Name.LocalName == "dDesDisRec");
            if (hasCode || hasName)
            {
                doc.Skipped.Add("Distrito del receptor: sin cotejo territorial con tabla 2.1. La emisión no acredita vigencia al procesar.");
                var current = Issued?.Date >= new DateTime(2026, 12, 4);
                var issue = hasCode && description == "" ? (hasName ? "Descripción vacía" : "Descripción ausente") :
                    !hasCode ? "Descripción sin código. Revisar correspondencia" :
                    !Match(code, "[0-9]{1,4}") ? "Formato de código inválido" :
                    description.Length > 80 ? "Descripción superior a 80 caracteres" : null;
                if (issue != null)
                {
                    var field = !hasCode || issue.StartsWith("Formato") ? "cDisRec" : "dDesDisRec";
                    report.Issues.Add(new("Advertencia", issue + ". D221/D222 · " + (current ? "NT 28 según emisión. Confirmar fecha de procesamiento." : "Aplicación histórica sin confirmar."), category, doc.Number, field, PathOf(recipient) + "/" + field, Short(recipient.Read(field)), field == "cDisRec" ? "Código territorial de 1 a 4 dígitos" : "Si existe D221, descripción de 1 a 80 caracteres", Recommendation: "Contrastar el distrito con la tabla territorial aplicable.", Source: "DNIT · MT 150 NT 28 §1.2 · https://www.dnit.gov.py/documents/20123/420595/NT_E_KUATIA_028_MT_V150.pdf/7f591bc6-6c18-4dde-bd80-bd400a0b14d9?t=1797598167741", Origin: "Revisión local", Cdc: doc.Cdc));
                }
            }
        }
        Format("iNatRec", "[12]", "1 o 2", 72);
        Format("iTiOpe", "[1-4]", "1 a 4", 72);
        Need("dNomRec", page: 73);
        if (F("iTiOpe") is "1" or "2" or "3" or "4" && F("cPaisRec") != "" && (F("iTiOpe") == "4") == (F("cPaisRec") == "PRY"))
            Fail("cPaisRec", F("cPaisRec"), F("iTiOpe") == "4" ? "país extranjero para B2F" : "PRY", "1320");
        if (Type == "4" && F("iNatRec") != "1") Fail("iNatRec", F("iNatRec"), "1 para autofactura", "1315");
        if (Type == "4" && F("iTiOpe") != "2") Fail("iTiOpe", F("iTiOpe"), "B2C para autofactura", "1316");
        if (Type != "4" && F("iNatRec") == "2" && F("iTiOpe") is "1" or "3") Fail("iTiOpe", F("iTiOpe"), "B2C o B2F para no contribuyente", "1300");
        if (!SifenEnvelope.Country.Contains(F("cPaisRec"))) Fail("cPaisRec", F("cPaisRec"), "país del XSD", page: 72);
        if (F("iNatRec") == "1")
        {
            if (F("dRucRec") == "") Need("dRucRec", "1304"); else Ruc("dRucRec", "dDVRec", "1309");
            if (F("iTiContRec") == "") Need("iTiContRec", "1302"); else Format("iTiContRec", "[12]", "1 o 2", 72);
            if (fields.ContainsKey("iTipIDRec")) Fail("iTipIDRec", F("iTipIDRec"), "omitir para contribuyente", "1311");
            if (fields.ContainsKey("dNumIDRec")) Fail("dNumIDRec", F("dNumIDRec"), "omitir para contribuyente", Issued >= new DateTime(2024, 9, 27) ? "1334" : null, page: 73);
        }
        else if (F("iNatRec") == "2")
        {
            if (fields.ContainsKey("iTiContRec")) Fail("iTiContRec", F("iTiContRec"), "omitir para no contribuyente", "1303");
            if (fields.ContainsKey("dRucRec")) Fail("dRucRec", F("dRucRec"), "omitir para no contribuyente", "1305");
            if (fields.ContainsKey("dDVRec")) Fail("dDVRec", F("dDVRec"), "omitir sin RUC", page: 72);
            if (F("iTiOpe") != "4") { Need("iTipIDRec", Issued >= new DateTime(2024, 9, 27) ? "1335" : "1310"); Need("dNumIDRec", "1314"); }
            if (fields.ContainsKey("iTipIDRec"))
            {
                Format("iTipIDRec", "[1-69]", "1 a 6 o 9", 72);
                Need("dDTipIDRec", page: 73);
            }
            if (fields.ContainsKey("dNumIDRec") && F("dNumIDRec").Length is 0 or > 20) Fail("dNumIDRec", F("dNumIDRec"), "1 a 20 caracteres", page: 73);
            if (F("iTipIDRec") == "5")
            {
                if (F("dNumIDRec") != "0") Fail("dNumIDRec", F("dNumIDRec"), "0 para innominado", page: 73);
                if (!F("dNomRec").Equals("Sin Nombre", StringComparison.OrdinalIgnoreCase)) Fail("dNomRec", F("dNomRec"), "Sin Nombre", page: 73);
                if (Issued >= new DateTime(2024, 9, 27))
                {
                    if (F("iTiOpe") != "2") Fail("iTipIDRec", "5", "innominado solo en B2C", "1333");
                    if (Type is "5" or "6" or "7") Fail("iTipIDRec", "5", "receptor identificado", "1331");
                }
                if (Issued >= new DateTime(2025, 1, 1) && F("iTipTra") is not ("13" or "") && Num(F(F("cMoneOpe") == "PYG" ? "dTotGralOpe" : "dTotalGs")) >= 7000000)
                    Fail("iTipIDRec", "5", "receptor identificado desde Gs. 7.000.000 salvo muestras médicas", "1321");
                else if (Issued < new DateTime(2025, 1, 1)) doc.Skipped.Add("Umbral histórico para innominados sin verificar.");
            }
        }
    }
    void Associations()
    {
        bool note = Type is "5" or "6";
        category = "Notas de crédito y débito";
        if (note)
        {
            if (!nodes.ContainsKey("gCamNCDE")) Need("gCamNCDE", "1450");
            var motives = new[] { "Devolución y Ajuste de precios", "Devolución", "Descuento", "Bonificación", "Crédito incobrable", "Recupero de costo", "Recupero de gasto", "Ajuste de precio" };
            if (!Match(F("iMotEmi"), "[1-8]")) Fail("iMotEmi", F("iMotEmi"), "motivo de 1 a 8", page: 79);
            else if (!motives[F("iMotEmi")[0] - '1'].Equals(F("dDesMotEmi"), StringComparison.OrdinalIgnoreCase)) Fail("dDesMotEmi", F("dDesMotEmi"), motives[F("iMotEmi")[0] - '1'], "1452");
        }
        else if (nodes.ContainsKey("gCamNCDE")) Fail("gCamNCDE", "", "omitir fuera de notas", "1451");
        category = "Documentos asociados";
        if ((note || Type == "4") && doc.Links.Count == 0) Fail("gCamDEAsoc", "", "documento asociado", "2400");
        if ((note || Type == "4") && doc.Links.Count > 1) Fail("gCamDEAsoc", doc.Links.Count.ToString(), "una referencia según MT 150, verificar régimen", "2415", "Advertencia");
        var seen = new HashSet<string>();
        foreach (var link in de.Elements().Where(x => x.Name.LocalName == "gCamDEAsoc"))
        {
            section = link;
            string Get(string k) => link.Read(k);
            var kind = Get("iTipDocAso"); var id = Get("dCdCDERef");
            if (kind is not ("1" or "2" or "3") || Type == "4" && kind != "3") Fail("iTipDocAso", kind, Type == "4" ? "3" : "1, 2 o 3", page: 189);
            if (kind == "3" && Type is "1" or "5" or "6" or "7") Fail("iTipDocAso", kind, "electrónico o impreso", "2434");
            if (Get("dRucFus") != "" && Issued >= new DateTime(2024, 9, 27) && Type is not ("5" or "6" or "7")) Fail("dRucFus", Get("dRucFus"), "omitir fuera de notas", "2444");
            if (kind == "1")
            {
                if (id == "") Fail("dCdCDERef", "", "CDC electrónico", "2402");
                else if (!ValidId(id)) Fail("dCdCDERef", id, "CDC con fecha y DV válidos", page: 57);
                else
                {
                    if (!seen.Add(id) || id == doc.Cdc) Fail("dCdCDERef", id, "revisar referencia repetida o al propio documento", level: "Advertencia", page: 189);
                    if ((Type == "1" && !id.StartsWith("01") && !id.StartsWith("07")) || ((note || Type == "7") && !id.StartsWith("01"))) Fail("dCdCDERef", id, Type == "1" ? "factura de anticipo o remisión" : "factura electrónica", "2414");
                    if (Date(id.Substring(25, 8), "yyyyMMdd") > Issued) Fail("dCdCDERef", id, "revisar fecha posterior a la emisión", level: "Advertencia", page: 57);
                    if (Get("dRucFus") != "" && Issued >= new DateTime(2024, 9, 27) && Get("dRucFus").PadLeft(8, '0') != id.Substring(2, 8)) Fail("dRucFus", Get("dRucFus"), id.Substring(2, 8), "2443");
                }
                doc.Skipped.Add("El CDC no acredita estado ni saldo. Comparar con el original para comprobar receptor y moneda.");
            }
            else if (id != "") Fail("dCdCDERef", id, "omitir con esta referencia", "2418");
            if (kind == "2")
            {
                foreach (var (key, length, code) in new[] { ("dNTimDI", 8, "2405"), ("dEstDocAso", 3, "2406"), ("dPExpDocAso", 3, "2407"), ("dNumDocAso", 7, "2408"), ("iTipoDocAso", 1, "2409") })
                    if (!Digits(Get(key), length)) Fail(key, Get(key), $"{length} dígitos", Get(key) == "" ? code : null, page: 190);
                if ((note || Type == "7") && Get("iTipoDocAso") != "1") Fail("iTipoDocAso", Get("iTipoDocAso"), "1 · factura", "2414");
                if (Date(Get("dFecEmiDI")) is not { } printed || printed > Issued) Fail("dFecEmiDI", Get("dFecEmiDI"), "fecha válida, revisar cronología", Get("dFecEmiDI") == "" ? "2411" : null, page: 191);
            }
            if (kind == "3") foreach (var k in new[] { "iTipCons", "dNumCons", "dNumControl" }) if (Get(k) == "") Fail(k, "", "dato de constancia", page: 192);
        }
        section = null;
    }
}
