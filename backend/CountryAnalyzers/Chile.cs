public class Chile() : Profile("Chile · SII", "DTE RUTEmisor TipoDTE", "TipoDTE|RznSoc RznSocEmisor|RUTEmisor|RznSocRecep|RUTRecep|FchEmis|TpoMoneda|TpoCambio|IVA|MntTotal")
{
    public override void Inspect(XElement root, Report report)
    {
        base.Inspect(root, report);
        foreach (var t in root.Nodes("Totales")) if (!t.Elements().Any(e => !new[] { "MntTotal", "MntNeto", "IVA", "MntExe", "TasaIVA" }.Contains(e.Name.LocalName)))
                Arithmetic.Check(t, report, "Totales", "MntTotal", t.Get("MntExe") == "" ? "MntNeto IVA" : "MntNeto IVA MntExe");
    }
}
