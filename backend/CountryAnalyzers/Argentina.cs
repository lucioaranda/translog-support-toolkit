public class Argentina() : Profile("Argentina · ARCA", "FECAESolicitar FECAEDetRequest FECAEDetResponse FECAEResponse FECAESolicitarResponse CondicionIVAReceptorId CbteDesde FECompConsultarResponse", "CbteTipo|RazonSocial|Cuit CUIT|NombreReceptor|DocNro|CbteFch|MonId|MonCotiz|ImpIVA|ImpTotal")
{
    public override void Inspect(XElement root, Report report)
    {
        base.Inspect(root, report);
        var items = root.Nodes("FECAEDetRequest", "FECAEDetResponse", "ResultGet").ToArray();
        if (items.Length == 0) items = [root];
        int i = 0;
        foreach (var item in items)
        {
            i++;
            var id = item.Number() is { Length: > 0 } num ? num : $"posición {i}";
            if ((item.Name.LocalName == "FECAEDetRequest" || item.Nodes("CondicionIVAReceptorId").Any() || item.Nodes("FECAESolicitar").Any()) && item.Get("CondicionIVAReceptorId") == "")
                report.Issues.Add(new("Error", $"Comprobante {id}: falta la condición de IVA del receptor (CondicionIVAReceptorId). Revisar la configuración fiscal del cliente."));
            Arithmetic.Check(item, report, id, "ImpTotal", "ImpNeto ImpIVA ImpTrib ImpOpEx ImpTotConc");
        }
    }
}
