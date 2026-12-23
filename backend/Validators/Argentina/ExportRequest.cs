using static ArcaXml;
using System.Globalization;

public static class ExportRequest
{
    const string Source = "WSFEXv1 · copia WSDL · https://github.com/ramiidv/arca-sdks/blob/abf9a2efc8cc255d9c9bf818715f916a9b2e0a17/packages/facturacion/wsdl/wsfexv1.wsdl";
    public static bool Inspect(XElement root, Report report)
    {
        var operations = root.Nodes("FEXAuthorize", "FEXAuthorizeResult", "FEXAuthorizeResponse").ToArray();
        if (operations.Length == 0) return false;
        report.Service = "WSFEXv1";
        // Alcance parcial hasta cotejar las reglas funcionales vigentes.
        report.AnalysisIncomplete = true;
        if (operations.Any(op => op.Name.NamespaceName is not ("" or "http://ar.gov.afip.dif.fexv1/")))
        {
            report.Issues.Add(new("Advertencia", "No se reconoce el espacio de nombres de exportación.", "Identificación", Kind: Diagnosis.Review));
            return true;
        }
        foreach (var op in operations.Where(x => x.Name.LocalName == "FEXAuthorize"))
        {
            var cmps = op.Children("Cmp").ToArray();
            if (cmps.Length != 1)
            {
                report.Issues.Add(new("Advertencia", "Se necesita un único Cmp para analizar la solicitud.", "Exportación", Field: "Cmp", Kind: Diagnosis.Review)); continue;
            }
            var cmp = cmps[0];
            string number = cmp.Field("Cbte_nro");
            report.Data.TryAdd("Tipo", cmp.Field("Cbte_Tipo"));
            report.Data.TryAdd("Número", number);
            report.Data.TryAdd("Moneda", cmp.Field("Moneda_Id"));
            void Check(string key, string expected, Func<string, bool> valid)
            {
                var raw = cmp.Field(key);
                if (cmp.Children(key).Count() == 1 && valid(raw)) return;
                report.Issues.Add(new("Error", "Campo ausente, repetido o con formato inválido en la solicitud de exportación.", "Exportación", number, key, PathOf(cmp) + "/" + key, raw, expected, Recommendation: "Informar una sola vez " + key + " con el formato indicado.", Source: Source, Origin: "WSFEXv1 · contrato", Kind: Diagnosis.Field(cmp.Child(key) != null, raw, Diagnosis.Format)));
            }
            foreach (var field in new[] { "Id", "Cbte_nro", "Cuit_pais_cliente" }) Check(field, "Entero de 64 bits", x => long.TryParse(x, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _));
            foreach (var field in new[] { "Cbte_Tipo", "Tipo_expo", "Dst_cmp", "Idioma_cbte" }) Check(field, "Entero de 16 bits", x => short.TryParse(x, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _));
            Check("Punto_vta", "Entero de 32 bits", x => int.TryParse(x, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _));
            Check("Imp_total", "Decimal con punto", DecimalFormat);
            if (cmp.Child("Moneda_ctz") != null) Check("Moneda_ctz", "Decimal con punto", DecimalFormat);
            report.Issues.Add(new("Información", "Cotización de exportación sin verificar. Se requiere la regla vigente y, cuando corresponda, el valor oficial de la fecha.", "Moneda", number, "Moneda_ctz", PathOf(cmp) + "/Moneda_ctz", Source: Source, Kind: Diagnosis.Review));
        }
        foreach (var result in operations.Where(x => x.Name.LocalName == "FEXAuthorizeResult"))
        {
            var auth = result.Child("FEXResultAuth");
            var err = result.Child("FEXErr");
            var code = err.Field("ErrCode");
            var rejected = auth.Field("Resultado") == "R";
            if (rejected || code is not ("" or "0"))
                report.Issues.Add(new("Error", (rejected ? "Rechazo declarado. " : "Error del servicio. ") + err.Field("ErrMsg") + " " + auth.Field("Motivos_Obs"), "Exportación", auth.Field("Cbte_nro"), rejected ? "Resultado" : "ErrCode", PathOf(result), Code: code, Origin: "WSFEXv1 · XML", Kind: Diagnosis.Reported));
        }
        return true;
    }
    static bool DecimalFormat(string value) => System.Text.RegularExpressions.Regex.IsMatch(value, @"\A[+-]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)\z", System.Text.RegularExpressions.RegexOptions.NonBacktracking);
}
