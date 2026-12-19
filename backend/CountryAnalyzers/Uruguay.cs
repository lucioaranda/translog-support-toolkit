public class Uruguay() : Profile("Uruguay · DGI", "CFE TipoCFE RUCEmisor", "TipoCFE|RznSoc|RUCEmisor|RznSocRecep|DocRecep|FchEmis|TpoMoneda|TpoCambio|MntIVATasaBasica MntIVATasaMin|MntTotal")
{
    public override void Inspect(XElement root, Report report)
    {
        base.Inspect(root, report);
        foreach (var total in root.Nodes("Totales"))
            Arithmetic.Check(total, report, "Total a pagar", "MntPagar", "MntTotal MontoNF");
    }
}