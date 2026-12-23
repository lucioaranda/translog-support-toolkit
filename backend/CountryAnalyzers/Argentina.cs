using static ArcaXml;
public class Argentina(ArcaCatalog catalog) : ICountryAnalyzer
{
    public string CountryCode => "AR";
    public string Authority => "ARCA";
    public string XmlNamespace => "http://ar.gov.afip.dif.FEV1/";
    public bool Strong(XElement root, HashSet<string> names) => names.Contains("FEXAuthorize") || names.Contains("FEXAuthorizeResponse") || names.Contains("FEXAuthorizeResult") || names.Any(n => n.StartsWith("FECAE", StringComparison.Ordinal) || n.StartsWith("FEComp", StringComparison.Ordinal) || n is "FeCAEReq" or "FEDetResponse") || root.DescendantsAndSelf().Any(n => n.Name.NamespaceName == XmlNamespace);
    public string Country => "Argentina · ARCA";
    public bool Matches(XElement root) => root.Nodes("FEXAuthorize", "FEXAuthorizeResponse", "FEXAuthorizeResult", "FECAESolicitar", "FECAEDetRequest", "FECAEDetResponse", "FEDetResponse", "FECAEResponse", "FECAESolicitarResponse", "CondicionIVAReceptorId", "CbteDesde", "FECompConsultarResponse", "FECAESolicitarResult", "FeCabResp", "FeCAEReq", "FECAEARegInformativoResponse").Any()
    || root.DescendantsAndSelf().Any(n => n.Name.LocalName.StartsWith("FECAEA", StringComparison.Ordinal) || n.Name.NamespaceName == "http://ar.gov.afip.dif.FEV1/" || n.Name.LocalName is "Err" or "Obs" or "Evt" or "Events" or "Errors" or "Observaciones" && (n.Child("Code") != null || n.Child("Msg") != null));
    public void Inspect(XElement root, Report report)
    {
        var ar = report.Arca = new([], []);
        if (ExportRequest.Inspect(root, report)) return;
        foreach (var request in root.Nodes("FECAESolicitar").SelectMany(x => x.Children("FeCAEReq")))
        {
            if (request.Children("FeCabReq").ToArray() is not [var cab] || request.Children("FeDetReq").ToArray() is not [var details]) continue;
            void Range(XElement node, string key, int max, string ruleCode, string path, string? number = null)
            {
                var raw = node.Field(key);
                var n = Numeric(raw);
                if (n > 0 && n <= max || catalog.Lookup(ruleCode) is not { } rule) return;
                // La ausencia es estructural. El código de rango corresponde a valores informados.
                report.Issues.Add(new(raw == "" ? "Advertencia" : "Error", raw == "" ? $"Falta completar {key}." : rule.Description, "Solicitud CAE", number, key, path + "/" + key, raw, key == "CbteTipo" ? "Entero positivo" : $"1 a {max}", raw == "" ? null : ruleCode,
                    Source: catalog.Source(rule.Page), Origin: "WSFEv1 · control local", Kind: Diagnosis.Field(node.Child(key) != null, raw, n < 0 ? Diagnosis.Format : Diagnosis.Invalid)));
            }
            Range(cab, "PtoVta", 99998, "10004", PathOf(cab));
            Range(cab, "CbteTipo", int.MaxValue, "10006", PathOf(cab));
            int position = 0;
            foreach (var detail in details.Children("FECAEDetRequest"))
            {
                var path = PathOf(detail) + $"[{++position}]";
                Range(detail, "CbteDesde", 99999999, "10008", path, detail.Field("CbteDesde"));
                Range(detail, "CbteHasta", 99999999, "10010", path, detail.Field("CbteDesde"));
            }
            if (cab.Children("CantReg").Count() != 1)
            {
                report.Issues.Add(new("Advertencia", "CantReg ausente o repetido. No se puede conciliar la cabecera con el detalle.", "Solicitud CAE", Field: "CantReg", Path: PathOf(cab) + "/CantReg", Source: catalog.Source(40), Origin: "Comprobación parcial", Kind: cab.Child("CantReg") == null ? Diagnosis.Missing : Diagnosis.Review));
                continue;
            }
            var value = cab.Field("CantReg");
            int count = details.Children("FECAEDetRequest").Count();
            var code = !int.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int declared) || declared is < 1 or > 9998 ? "10001" : declared != count ? "10002" : null;
            if (code != null && catalog.Lookup(code) is { } rule)
                report.Issues.Add(new("Error", rule.Description, "Solicitud CAE", Field: "CantReg", Path: PathOf(cab) + "/CantReg", Value: value, Expected: code == "10001" ? "1 a 9998" : count.ToString(), Code: code, Recommendation: "Revisar la cabecera y los detalles de esta solicitud.", Source: catalog.Source(rule.Page), Origin: "WSFEv1 · control local", Kind: Diagnosis.Field(true, value, code == "10002" ? Diagnosis.Conflict : !value.All(char.IsAsciiDigit) ? Diagnosis.Format : Diagnosis.Invalid)));
        }
        var contexts = new Dictionary<XElement, ArcaVoucher>();
        foreach (var h in root.Nodes("FeCabResp", "FECAECabResponse", "FECAESolicitarResult", "FECAESolicitarResponse", "FECAEResponse"))
            if (h.Field("Resultado") != "") ar.Results.Add(h.Field("Resultado"));
        var items = root.Nodes("FECAEDetRequest", "FECAEDetResponse", "FEDetResponse", "ResultGet").ToArray();
        if (items.Length == 0 && (root.Child("CbteDesde") != null || root.Child("CondicionIVAReceptorId") != null)) items = [root];
        int i = 0;
        foreach (var item in items)
        {
            var req = item.Name.LocalName == "FECAEDetRequest";
            if (item.Ancestors().Any(contexts.ContainsKey)) throw new InvalidDataException("Los detalles ARCA no pueden anidarse.");
            var scope = item.AncestorsAndSelf().FirstOrDefault(x => x.Name.LocalName is "FeCAEReq" or "FECAESolicitarResult" or "FECAESolicitar" or "FECAESolicitarResponse" or "FECAEResponse" or "FECompConsultarResult") ?? root;
            var header = scope.Child(req ? "FeCabReq" : "FeCabResp") ?? scope;
            var fields = item.SelectFields("CbteTipo PtoVta Cuit CbteDesde CbteHasta CbteNro CbteFch DocTipo DocNro CondicionIVAReceptorId MonId MonCotiz ImpNeto ImpIVA ImpTrib ImpTotal ImpOpEx ImpTotConc Resultado CAE CAEFchVto CodAutorizacion FchVto EmisionTipo");
            foreach (var key in new[] { "CbteTipo", "PtoVta", "Cuit" })
                if (header.Field(key) != "") fields.TryAdd(key, header.Field(key));
            var auth = (scope.Name.LocalName == "FeCAEReq" ? scope.Parent : scope)?.Child("Auth");
            if (auth.Field("Cuit") != "") fields.TryAdd("Cuit", auth.Field("Cuit"));
            if (fields.Values.Any(x => x.Length > 128)) throw new InvalidDataException("Campo escalar ARCA demasiado extenso.");
            var type = catalog.Type(Numeric(fields.GetValueOrDefault("CbteTipo", "")), Date(item.Field("CbteFch")));
            var vat = catalog.Vat;
            string[] allowed = type == null ? [] : vat.Allowed[type.Group].Select(v => $"{v} · {vat.Names[v]}").ToArray();
            var number = item.Field("CbteDesde");
            if (number == "") number = item.Field("CbteNro");
            i++;
            var v = new ArcaVoucher(number == "" ? $"posición {i}" : number, PathOf(item) + $"[{i}]", fields, type, vat.Names.GetValueOrDefault(Numeric(item.Field("CondicionIVAReceptorId"))), allowed, []);
            contexts[item] = v; ar.Vouchers.Add(v);
            var doc = new ArcaDocument(catalog, report, item, v);
            AssociatedDocumentsValidator.Check(doc, req);
            if (req)
            {
                foreach (var field in item.Elements().Where(x => !x.HasElements && string.IsNullOrWhiteSpace(x.Value) && x.Name.LocalName is not ("CondicionIVAReceptorId" or "CbtesAsoc" or "PeriodoAsoc" or "MonId" or "MonCotiz") && !x.Name.LocalName.StartsWith("Imp")))
                    doc.Add("Advertencia", "Estructura", field.Name.LocalName, "Campo vacío: " + field.Name.LocalName, kind: Diagnosis.Empty);

                VatConditionValidator.Check(doc);
                ArcaArithmeticValidator.Check(doc);
                Currency.Check(doc);
            }
        }
        if (ar.Results.Count == 0 && !contexts.ContainsKey(root) && root.Field("Resultado") != "") ar.Results.Add(root.Field("Resultado"));
        if (ar.Vouchers.FirstOrDefault() is { } first)
        {
            foreach (var (k, label) in new Dictionary<string, string> { { "CbteTipo", "Tipo" }, { "Cuit", "ID emisor" }, { "DocNro", "ID receptor" }, { "CbteFch", "Fecha" }, { "MonId", "Moneda" }, { "MonCotiz", "Tipo de cambio" }, { "ImpIVA", "Impuestos" }, { "ImpTotal", "Total" } })
                if (first.Fields.TryGetValue(k, out var val)) report.Data[label] = val;
        }
        ArcaResponseValidator.Check(root, report, catalog, contexts);
    }
}
