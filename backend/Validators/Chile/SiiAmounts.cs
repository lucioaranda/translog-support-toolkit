using static SiiXml;
using System.Globalization;
public partial class SiiValidator
{
    static string Text(decimal n) => n.ToString("0.############################", CultureInfo.InvariantCulture);
    decimal Round(decimal n) => decimal.Round(n, export ? 4 : 0, MidpointRounding.AwayFromZero);
    void Compare(XElement? p, string k, decimal? expected, string formula, bool review = false, string source = SiiCatalog.Format)
    {
        if (expected == null || p.Amount(k) is not decimal actual) { doc.Skipped.Add($"{k} · faltan operandos para {formula}"); return; }
        decimal diff = actual - expected.Value;
        if (diff == 0) doc.Checks.Add($"{k} = {formula}");
        else
        {
            bool near = Math.Abs(diff) <= (export ? 0.0001m : 1m);
            Flag(p, k, $"{k} · {formula} · diferencia {Text(diff)}" + (near ? " · posible redondeo" : ""), Text(expected.Value), "Importes", review || near, source, kind: Diagnosis.Amount);
        }
    }
    void Amounts(DateOnly? date)
    {
        bool gross = id.Read("MntBruto") == "1" || ticket && id.Read("IndMntNeto") != "2";
        bool textNote = type is "61" or "112" && refs.Any(r => r.Read("CodRef") == "2");
        foreach (var n in body.Nodes("QtyItem", "PrcItem", "MontoItem", "DescuentoPct", "DescuentoMonto", "RecargoPct", "RecargoMonto", "ValorDR", "IVA", "MntTotal", "MntNeto", "MntExe", "MontoImp", "TasaImp", "TasaIVA", "MntPago", "TpoCambio", "MntFlete", "MntSeguro", "PesoBruto", "PesoNeto"))
            if (Num(n.Value.Trim()) == null) Flag(n.Parent, n.Name.LocalName, "Número inválido o fuera de rango", category: "Importes", kind: Diagnosis.Field(true, n.Value, Diagnosis.Format));
        if (lines.Length == 0) Flag(body, "Detalle", "Sin líneas de detalle");
        for (int j = 0; j < lines.Length; j++)
        {
            item = j + 1; var line = lines[j];
            if (line.Amount("NroLinDet") != item) Flag(line, "NroLinDet", "Numeración de detalle", item.ToString()!);
            Require(line, "NmbItem", "MontoItem");
            foreach (var product in line.Many("CdgItem")) Require(product, "TpoCodigo", "VlrCodigo");
            foreach (var code in line.Many("CodImpAdic").Where(n => !n.HasElements))
            {
                if (!SiiSecurity.Tax.Contains(code.Value)) Flag(line, "CodImpAdic", "Impuesto fuera del XSD");
                else if (!taxes.Any(t => t.Read("TipoImp") == code.Value)) Flag(line, "CodImpAdic", "Sin impuesto homólogo en cabecera", review: true);
            }
            if (textNote || line.Read("IndExe") is "4" or "5") { Compare(line, "MontoItem", 0, "corrección de texto o indicador 4/5"); continue; }
            decimal? basis = line.Amount("QtyItem") * line.Amount("PrcItem");
            decimal? Adjustment(string name)
            {
                if (line.Cl(name + "Pct") != null)
                {
                    var pct = line.Amount(name + "Pct");
                    decimal? calc = basis * pct is decimal v ? Round(v / 100) : null;
                    if (line.Cl(name + "Monto") == null) return calc;
                    Compare(line, name + "Monto", calc, "cantidad × precio × porcentaje / 100", true);
                }
                return line.Cl(name + "Monto") == null ? 0 : line.Amount(name + "Monto");
            }
            var amount = basis - Adjustment("Descuento") + Adjustment("Recargo");
            Compare(line, "MontoItem", amount is decimal a ? Round(a) : null, "cantidad × precio − descuento + recargo", export);
        }
        item = null;
        if (type == "52" || type == "43") { doc.Skipped.Add("Totales de guía o liquidación sujetos a modalidad."); return; }
        Require(tot, "MntTotal");
        var net = tot.Amount("MntNeto"); var vat = tot.Amount("IVA"); var rate = tot.Amount("TasaIVA"); var exempt = tot.Amount("MntExe");
        if (type is "34" or "41" || export)
        {
            if (vat > 0) Flag(tot, "IVA", "IVA informado en documento exento o exportación", category: "IVA", review: true);
        }
        else if (net > 0)
        {
            if (date >= new DateOnly(2003, 10, 1) && rate != null && rate != 19) Flag(tot, "TasaIVA", "Revisar tasa general aplicable", "19", "IVA", true, "Circular 47 · https://www.sii.cl/documentos/circulares/2003/circu47.htm");
            if (rate != null) Compare(tot, "IVA", Round(net.Value * rate.Value / 100), "MntNeto × TasaIVA / 100");
            else doc.Skipped.Add("IVA · tasa no informada.");
        }
        if (lines.Length > 0 && lines.All(l => l.Amount("MontoItem") != null && l.Read("IndExe") is "" or "1") && (!gross || taxes.Length == 0))
        {
            foreach (bool free in new[] { false, true })
            {
                var subset = lines.Where(l => (l.Read("IndExe") == "1" || export || type is "34" or "41") == free).ToArray();
                if (subset.Length == 0) continue;
                decimal? sum = subset.Sum(l => l.Amount("MontoItem"));
                foreach (var m in body.Many("DscRcgGlobal"))
                {
                    if (m.Read("IndExeDR") is not ("" or "1")) { sum = null; break; }
                    if ((m.Read("IndExeDR") == "1") != free) continue;
                    var value = m.Amount("ValorDR");
                    sum += (m.Read("TpoMov") switch { "D" => -1, "R" => 1, _ => (int?)null }) * (m.Read("TpoValor") switch { "$" => value, "%" => sum * value is decimal product ? Round(product / 100) : null, _ => null });
                }
                if (free) Compare(tot, "MntExe", sum, "líneas exentas ajustadas", true);
                else if (gross) Compare(tot, "MntTotal", sum + (exempt ?? 0), "líneas brutas ajustadas + exento", true);
                else Compare(tot, "MntNeto", sum, "líneas afectas ajustadas", true);
            }
        }
        else doc.Skipped.Add("Suma de líneas · faltan datos o hay indicadores especiales.");
        SpecialTaxes();
        decimal? delta = 0;
        decimal? retained = 0;
        foreach (var tax in taxes)
        {
            string code = Code(tax);
            if (!SiiSecurity.Tax.Contains(code)) Flag(tax, "TipoImp", "Código de impuesto fuera del XSD", "ImpAdicDTEType", "Impuestos");
            Require(tax, "MontoImp");
            bool retention = code is "15" or "30" or "301" or "31" or "32" or "321" or "33" or "331" or "34" or "341";
            if (retention) retained += tax.Amount("MontoImp");
            if (code == "15" && type == "46" && taxes.Length == 1) Compare(tax, "MontoImp", vat, "IVA retenido total");
            delta += code switch { _ when retention && type is "46" or "56" or "61" => -tax.Amount("MontoImp"), "17" or "18" or "19" or "23" or "24" or "25" or "26" or "27" => tax.Amount("MontoImp"), _ => null };
        }
        if (type == "46" && tot.Cl("IVANoRet") != null && retained > 0 && taxes.All(t => Code(t) is "15" or "30" or "301" or "31" or "32" or "321" or "33" or "331" or "34" or "341")) Compare(tot, "IVANoRet", vat - retained, "IVA − IVA retenido por producto", true);
        if (tot?.Elements().Any(n => n.Name.LocalName is not ("MntNeto" or "MntExe" or "IVA" or "TasaIVA" or "MntTotal" or "ImptoReten" or "IVANoRet" or "MontoNF" or "MontoPeriodo" or "SaldoAnterior" or "VlrPagar" or "TpoMoneda")) == true || id.Read("FmaPagExp") == "21") delta = null;
        if (tot.Cl("MntExe") != null && exempt == null) delta = null;
        if ((export || type is "34" or "41") && tot.Cl("MntNeto") == null && tot.Cl("IVA") == null) Compare(tot, "MntTotal", exempt + delta, "exento e impuestos");
        else Compare(tot, "MntTotal", net + vat + (exempt ?? 0) + delta, "neto + IVA + exento + adicionales − retenciones");
        if (tot.Cl("MontoPeriodo") != null) Compare(tot, "MontoPeriodo", tot.Amount("MntTotal") + tot.Amount("MontoNF"), "MntTotal + MontoNF");
        if (tot.Cl("VlrPagar") != null) Compare(tot, "VlrPagar", tot.Amount("MontoPeriodo") + tot.Amount("SaldoAnterior"), "período + saldo anterior", true);
        var payments = id.Many("MntPagos");
        if (payments.Length > 0 && payments.All(p => p.Amount("MntPago") != null) && id.Cl("SaldoInsol") != null) Compare(id, "SaldoInsol", payments.Sum(p => p.Amount("MntPago")), "suma de pagos programados", true);
        if (id.Cl("SaldoInsol") != null) Compare(id, "SaldoInsol", tot.Amount("MntTotal") - id.Amount("MntCancel"), "total − cancelado", true);
    }
    void Currency()
    {
        var other = h.Cl("OtraMoneda"); var fx = other.Amount("TpoCambio");
        foreach (var n in body.Nodes("TpoMoneda")) if (!SiiSecurity.Money.Contains(n.Value)) Flag(n.Parent, "TpoMoneda", "Moneda fuera del catálogo XSD", "TipMonType", "Moneda");
        if (other != null) Require(other, "TpoMoneda", "MntTotOtrMnda");
        if (fx <= 0) Flag(other, "TpoCambio", "Tipo de cambio no positivo", category: "Moneda");
        if (!export)
        {
            if (other != null) doc.Skipped.Add("Conversión secundaria nacional sin convención de cotización confirmada.");
            return;
        }
        Require(tot, "TpoMoneda");
        if (tot.Read("TpoMoneda") is not ("" or "PESO CL"))
        {
            if (other.Read("TpoMoneda") != "PESO CL") Flag(other, "TpoMoneda", "Revisar conversión de exportación", "PESO CL", "Exportación", true);
            else if (fx > 0)
            {
                foreach (var k in new[] { "MntTotal", "MntExe" })
                {
                    string target = k == "MntTotal" ? "MntTotOtrMnda" : "MntExeOtrMnda";
                    if (tot.Amount(k) * fx is decimal v)
                    {
                        doc.Data[target + " esperado (CLP)"] = Text(Round(v));
                        Compare(other, target, Round(v), k + " × TpoCambio (CLP por unidad)", true);
                    }
                }
            }
            else doc.Skipped.Add("Conversión a CLP sin tipo de cambio utilizable.");
        }
        var customs = h.Cl("Transporte").Cl("Aduana");
        if (customs != null) foreach (var field in new[] { "PesoNeto", "PesoBruto", "MntFlete", "MntSeguro", "TotBultos" }) if (customs.Amount(field) < 0) Flag(customs, field, "Magnitud negativa en Aduana", category: "Exportación");
        if (customs == null) { doc.Skipped.Add("Sin datos de Aduana para contrastar."); return; }
        var packs = customs.Many("TipoBultos");
        if (packs.Length > 0 && packs.All(p => p.Amount("CantBultos") != null)) Compare(customs, "TotBultos", packs.Sum(p => p.Amount("CantBultos")), "suma de bultos", true);
        if (customs.Read("CodUnidPesoBruto") != "" && customs.Read("CodUnidPesoBruto") == customs.Read("CodUnidPesoNeto") && customs.Amount("PesoNeto") > customs.Amount("PesoBruto")) Flag(customs, "PesoNeto", "Peso neto superior al bruto", review: true);
    }
}
