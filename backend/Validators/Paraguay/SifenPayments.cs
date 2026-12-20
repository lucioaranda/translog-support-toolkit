public partial class SifenValidator
{
    void Payments()
    {
        category = "Pagos";
        if (Type is not ("1" or "4"))
        {
            if (nodes.ContainsKey("gCamCond")) Fail("gCamCond", "", "omitir condición de operación", "1501");
            return;
        }
        bool cash = F("iCondOpe") == "1";
        if (!cash && F("iCondOpe") != "2") { Fail("iCondOpe", F("iCondOpe"), "1 contado o 2 crédito", !nodes.ContainsKey("gCamCond") ? "1500" : null, page: 81); return; }
        if (Type == "4" && !cash) Fail("iCondOpe", "2", "1 para autofactura", "1503");
        var payments = de.Nodes("gPaConEIni").ToList();
        if ((cash || fields.ContainsKey("dMonEnt")) && payments.Count == 0) Fail("gPaConEIni", "", "forma de pago", cash ? "1550" : "1551");
        if (!cash && !fields.ContainsKey("dMonEnt") && payments.Count > 0) Fail("gPaConEIni", "", "omitir sin entrega inicial", "1552");
        foreach (var p in payments)
        {
            section = p;
            if (!Match(p.Read("iTiPago"), "[1-9]|1[0-9]|2[01]|99")) Fail("iTiPago", p.Read("iTiPago"), "medio de pago v150", page: 82);
            if (!SifenEnvelope.Currency.Contains(p.Read("cMoneTiPag"))) Fail("cMoneTiPag", p.Read("cMoneTiPag"), "moneda del XSD", page: 83);
            if (Num(p.Read("dMonTiPag")) == null) Fail("dMonTiPag", p.Read("dMonTiPag"), "importe decimal", page: 83);
            if (p.Read("cMoneTiPag") != "PYG" && Num(p.Read("dTiCamTiPag")) is not > 0) Fail("dTiCamTiPag", p.Read("dTiCamTiPag"), "cambio positivo", "1556");
            if (p.Read("cMoneTiPag") == "PYG" && p.Read("dTiCamTiPag") != "") Fail("dTiCamTiPag", p.Read("dTiCamTiPag"), "omitir para PYG", "1557");
        }
        section = null;
        if (payments.Any(p => p.Read("cMoneTiPag") != F("cMoneOpe"))) doc.Skipped.Add("Conciliación de pagos en monedas diferentes.");
        else if (payments.Count > 0 && Sum(payments.Select(p => Num(p.Read("dMonTiPag")))) is { } paid && N(cash ? "dTotGralOpe" : "dMonEnt") is { } target && paid != target)
            Fail("dMonTiPag", Text(paid), "revisar suma frente a " + Text(target) + " y vuelto", level: "Advertencia", page: 83);
        if (cash) { if (nodes.ContainsKey("gPagCred")) Fail("gPagCred", "", "omitir para contado", "1701"); return; }
        if (!nodes.ContainsKey("gPagCred")) Fail("gPagCred", "", "detalle de crédito", "1700");
        var plan = F("iCondCred"); var dues = de.Nodes("gCuotas").ToList();
        if (plan == "1") Need("dPlazoCre", "1703");
        else if (plan == "2")
        {
            Need("dCuotas", "1705");
            if (dues.Count == 0) Fail("gCuotas", "", "detalle de cuotas", "1750");
            else if (Num(F("dCuotas")) != dues.Count) Fail("dCuotas", F("dCuotas"), dues.Count.ToString(), level: "Advertencia", page: 85);
        }
        else Fail("iCondCred", plan, "1 plazo o 2 cuotas", page: 85);
        if (plan != "2" && dues.Count > 0) Fail("gCuotas", "", "omitir sin cuotas", "1751");
        if (plan != "2" && fields.ContainsKey("dCuotas")) Fail("dCuotas", F("dCuotas"), "omitir sin cuotas", "1706");
        if (plan != "1" && fields.ContainsKey("dPlazoCre")) Fail("dPlazoCre", F("dPlazoCre"), "omitir sin plazo", "1704");
        foreach (var d in dues)
        {
            section = d;
            if (!SifenEnvelope.Currency.Contains(d.Read("cMoneCuo"))) Fail("cMoneCuo", d.Read("cMoneCuo"), "moneda del XSD", page: 86);
            if (Num(d.Read("dMonCuota")) == null) Fail("dMonCuota", d.Read("dMonCuota"), "importe decimal", page: 86);
            if (d.Read("dVencCuo") is { Length: > 0 } date && (Date(date) == null || Date(date) < Issued?.Date)) Fail("dVencCuo", date, "fecha válida desde la emisión", level: "Advertencia", page: 86);
        }
        section = null;
        if (dues.Count > 0 && dues.All(d => d.Read("cMoneCuo") == F("cMoneOpe")))
        {
            if (Sum(dues.Select(d => Num(d.Read("dMonCuota")))) + N("dMonEnt") is { } sum && N("dTotGralOpe") is { } total && sum != total)
                Fail("dMonCuota", Text(sum), "revisar cuotas y entrega frente a " + Text(total), level: "Advertencia", page: 86);
            else if (N("dMonEnt") == null) Skip("cuotas más entrega inicial");
        }
    }
}
