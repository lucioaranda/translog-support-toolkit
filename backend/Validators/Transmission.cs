public static class Transmission
{
    public static void Classify(Report report, XElement root)
    {
        report.Service ??= report.Authority switch { "ARCA" => "WSFEv1", "SII" => "DTE", "SIFEN" => "DE", "DGI" => "CFE", _ => null };
        var request = report.Service switch
        {
            "WSFEXv1" => root.Nodes("FEXAuthorize").Any(),
            "WSFEv1" => root.Nodes("FECAEDetRequest").Any(),
            "DTE" => report.Sii?.Documents.Count > 0,
            "DE" => report.Sifen?.Documents.Any(d => d.Version == "150") == true,
            "CFE" => report.Dgi?.Documents.Count > 0,
            _ => false
        };
        report.AnalysisIncomplete |= !request || report.Data["Identificación"].Contains(" · parcial") ||
            report.Sifen?.Documents.Any(d => d.Version != "150") == true ||
            report.Issues.Any(i => i.Field == "TipoDTE" && i.Kind == Diagnosis.Warning || i.Field == "TipoCFE" && i.Category == "Identificación");
        if (report.Service == "WSFEv1" && report.Arca is { } ar)
        {
            report.AnalysisIncomplete |= !root.Nodes("FeCabReq").Any() || ar.Vouchers.Any(v => v.Path.Contains("FECAEDetRequest") && v.Type == null);
            foreach (var voucher in ar.Vouchers.Where(v => v.Fields.GetValueOrDefault("Resultado") == "R" && !v.Path.Contains("FECAEDetRequest")))
                Reject(voucher.Number, voucher.Path + "/Resultado");
            if (ar.Results.Contains("R") && !ar.Vouchers.Any(v => v.Fields.GetValueOrDefault("Resultado") == "R")) Reject(null, "Resultado");
        }
        for (int index = 0; index < report.Issues.Count; index++)
        {
            var i = report.Issues[index];
            string disposition = i.Kind switch
            {
                Diagnosis.Reported when Rejected(report.Service, i) => "rejection",
                Diagnosis.Reported => i.Level == "Información" ? "information" : "warning",
                Diagnosis.Review => "unverified",
                _ when i.Field == "CondicionIVAReceptorId" && i.Origin == "Estructura" && i.Kind is Diagnosis.Missing or Diagnosis.Empty => "unverified",
                _ when i.Kind == Diagnosis.Amount && report.Service == "WSFEv1" && report.AnalysisIncomplete => "unverified",
                _ when request && Confirmed(report.Service, i) => "blocker",
                _ when i.Category == "Firma" && i.Severity is "warning" or "error" => "unverified",
                _ when i.Severity is "error" or "warning" => "warning",
                _ => "information"
            };
            report.Issues[index] = i with { Disposition = disposition };
        }
        void Reject(string? number, string path) => report.Issues.Add(new Issue("Información", "Resultado R declarado en la respuesta de ARCA.", "Autorización", number, "Resultado", path, "R", Origin: "ARCA · XML", Kind: Diagnosis.Reported) { Authority = report.Authority, CountryCode = report.CountryCode, RuleId = "ARCA.reported.Resultado" });
    }
    static bool Rejected(string? service, Issue i) => service switch
    {
        "WSFEv1" => i.Field == "Resultado" && i.Value == "R" || i.Origin == "ARCA · XML" && i.Level == "Error",
        "WSFEXv1" => i.Field == "Resultado",
        "CFE" => i.Field == "Estado" && i.Code is "BE" or "BR" or "BS" or "BA" || i.Field == "Motivo" && i.Level == "Error",
        "DE" => i.Origin == "SIFEN · XML" && i.Level == "Error",
        "DTE" => i.Level == "Error" && i.Field is "ESTADO" or "STATUS" or "EstadoRecepDTE" or "EstadoRecepEnv",
        _ => false
    };
    static bool Confirmed(string? service, Issue i)
    {
        if (i.Category == "XSD") return i.Level == "Error" && service is "CFE" or "DTE" or "DE";
        if (i.Kind is Diagnosis.Warning or "information" or "passed") return false;
        return service switch
        {
            "WSFEXv1" => i.Origin == "WSFEXv1 · contrato" && i.Kind is Diagnosis.Missing or Diagnosis.Empty or Diagnosis.Format,
            "WSFEv1" => i.Category == "Solicitud CAE" && i.Field is "CantReg" or "PtoVta" or "CbteTipo" or "CbteDesde" or "CbteHasta" ||
                i.Path?.Contains("FECAEDetRequest") == true && (i.Kind == Diagnosis.Amount && i.Code is "10048" or "10023" or "10029" or "10061" ||
                i.Code is "10037" or "10038" or "10039" ||
                i.Field == "DocTipo" && i.Expected == "80" || i.Field == "CbteFch" && i.Kind == Diagnosis.Format ||
                i.Level == "Error" && i.Category is "Condición de IVA" or "Comprobantes asociados" or "Importes e impuestos"),
            "DE" => i.Origin == "Local · sin autorización" && i.Level == "Error" && i.Field != "Importes" && (i.Kind != Diagnosis.Amount || i.Code != null),
            "DTE" => i.Origin?.StartsWith("Local · línea ") == true && i.Level == "Error" && i.Field != null && i.Kind != Diagnosis.Amount,
            "CFE" => Dgi(i),
            _ => false
        };
    }
    static bool Dgi(Issue i)
    {
        if (i.Category == "Firma") return i.Level == "Error";
        if (i.Kind is Diagnosis.Amount or Diagnosis.Review) return false;
        return i.Field switch
        {
            "RUCEmisor" or "DocRecep" => i.Kind is Diagnosis.Format or Diagnosis.Missing or Diagnosis.Empty,
            "Referencia" or "NroCFERef" or "Receptor" => i.Kind is Diagnosis.Missing or Diagnosis.Empty,
            "TipoCFE" => i.Kind is Diagnosis.Empty or Diagnosis.Missing,
            "RznSoc" or "FmaPago" or "ClauVenta" or "Serie" or "Nro" or "FchEmis" or "CAE_ID" or "DNro" or "HNro" or "FecVenc" or "TpoMoneda" or "TpoCambio" or "Detalle" or "NroLinDet" or "CantLinDet" or "CodPaisRecep" or "TipoDocRecep" => true,
            _ => false
        };
    }
}
