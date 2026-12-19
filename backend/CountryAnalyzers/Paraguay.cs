public class Paraguay() : Profile("Paraguay · SIFEN", "rDE DE dNumIDRec dCdCDERef iTiDE", "dDesTiDE iTiDE|dNomEmi|dRucEm|dNomRec|dNumIDRec dRucRec|dFeEmiDE|cMoneOpe|dTiCam|dTotIVA|dTotGralOpe dTotOpe")
{
    public override void Inspect(XElement root, Report report)
    {
        base.Inspect(root, report);
        foreach (var total in root.Nodes("gTotSub"))
            Arithmetic.Check(total, report, "Subtotales", "dTotOpe", "dSubExe dSubExo dSub5 dSub10");
    }
}