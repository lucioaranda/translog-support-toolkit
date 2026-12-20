using static SiiXml;
public partial class SiiValidator
{
    const string June = "Validaciones junio 2026 · https://www.sii.cl/servicios_online/docs/instructivo_sobre_validaciones_dte.pdf#page=6";
    static string Code(XElement tax) => tax.Read("TipoImp") is "" ? tax.Read("TpoImp") : tax.Read("TipoImp");
    void SpecialTaxes()
    {
        var details = lines.SelectMany(line => line.Many("CodImpAdic")).Where(n => n.HasElements).ToArray();
        foreach (var n in taxes.Concat(details))
        {
            bool header = n.Name.LocalName == "ImptoReten";
            var code = header ? Code(n) : n.Read("TpoImpD");
            string prefix = header ? "TIE" : "IE", amount = header ? "MontoImp" : "MontoImpD";
            if (!header && !taxes.Any(t => Code(t) == code)) Flag(n, "TpoImpD", "Sin impuesto coincidente en cabecera", category: "Impuestos", review: true, source: June);
            if (n.Cl(prefix + "Base") == null && n.Cl(prefix + "Variable") == null) continue;
            if (code is not ("28" or "35" or "51" or "52") || n.Amount(prefix + "Base") == null || n.Amount(prefix + "Variable") == null)
                Flag(n, prefix + "Base", "Revisar código de combustible y par de componentes fijo y variable", category: "Impuestos", review: true, source: June);
            else Compare(n, amount, n.Amount(prefix + "Base") + n.Amount(prefix + "Variable"), prefix + "Base + " + prefix + "Variable", true, June);
        }
        foreach (var tax in taxes)
        {
            var group = details.Where(n => n.Read("TpoImpD") == Code(tax)).ToArray();
            foreach (var (k, v) in new[] { ("TIEBase", "IEBase"), ("TIEVariable", "IEVariable"), ("MontoImp", "MontoImpD") })
            {
                if (group.Length == 0 && k == "MontoImp" || tax.Cl(k) == null && !group.Any(n => n.Cl(v) != null)) continue;
                if (tax.Cl(k) == null || group.Length == 0 || group.Any(n => n.Amount(v) == null)) Flag(tax, k, "Sin desglose completo para " + v, category: "Impuestos", review: true, source: June);
                else Compare(tax, k, group.Sum(n => n.Amount(v)), "suma de " + v, true, June);
            }
        }
    }
}
