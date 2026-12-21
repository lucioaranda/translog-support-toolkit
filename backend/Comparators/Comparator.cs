public static class Comparator
{
    const string Hint = "Identificación diferente. Para evaluar 2441 se requiere una referencia electrónica inequívoca y comparar los receptores.";
    public static Comparison Compare(Document a, Document b)
    {
        var spaces = new Dictionary<string, int>();
        bool ar = a.Report.Country.Contains("ARCA") && b.Report.Country.Contains("ARCA");
        bool py = a.Report.Country.Contains("SIFEN") && b.Report.Country.Contains("SIFEN");
        var left = Flatten(a.Root, ar, spaces);
        var right = Flatten(b.Root, ar, spaces);
        var rows = new List<Row>();
        void Add(string key, string? x, string? y, string? detail = null)
        {
            var status = x == null ? "Adicional" : y == null ? "Faltante" : x == "" || y == "" ? "Vacío" : x == y ? "Igual" : "Diferente";
            var description = status switch
            {
                "Adicional" => "Solo en el comparado",
                "Faltante" => "Solo en el original",
                "Vacío" => "Campo sin contenido",
                "Igual" => "Coinciden",
                _ => "Valores distintos"
            };
            if (status != "Igual")
            {
                if (py && b.Report.Sifen?.Documents.All(d => d.Version != "150") != false && x != null && y != null && key.EndsWith("dNumIDRec")) description = Hint;
                if (ar && key.EndsWith("CondicionIVAReceptorId") && (x == "" || y == ""))
                    description = "Falta la condición de IVA del receptor. Revisar la configuración fiscal del cliente. Una respuesta puede omitir este campo.";
            }
            rows.Add(new(key, x, y, status, detail ?? description));
        }
        if (py && b.Report.Sifen?.Documents.All(d => d.Version != "150") != false && (b.Root.Get("iTiDE") == "5" || b.Root.Nodes("dCdCDERef", "gCamDEAsoc").Any() || b.Root.Get("dDesTiDE").Contains("crédito", StringComparison.OrdinalIgnoreCase)))
        {
            var cdc = a.Root.Nodes("DE").FirstOrDefault()?.Attribute("Id")?.Value ?? a.Root.Get("CDC dCDC");
            var references = b.Root.Nodes("dCdCDERef").Select(n => n.Value.Trim()).ToList();
            var match = cdc != "" && references.Contains(cdc);
            Add("CDC asociado", cdc, match ? cdc : string.Join(", ", references), match ? "CDC vinculado correctamente." : "Verificar el CDC asociado de la nota de crédito frente a DE/@Id de la factura.");
        }
        if (a.Report.Country != b.Report.Country || a.Report.Country == "Sin identificar")
            rows.Add(new("Identificación", a.Report.Country, b.Report.Country, "Revisar", "Perfiles distintos o sin confirmar. Solo comparación estructural."));
        if (ar) ArcaComparator.AddRows(a.Report, b.Report, rows);
        foreach (var key in left.Keys.Union(right.Keys)) Add(key, left.GetValueOrDefault(key), right.GetValueOrDefault(key));
        return new(a.Report, b.Report, rows.OrderBy(r => r.Status == "Igual").ToList(), a.Report.Dgi is { } uyA && b.Report.Dgi is { } uyB ? DgiComparator.Compare(uyA, uyB) : a.Report.Sii != null && b.Report.Sii != null ? SiiComparator.Compare(a, b) : py && a.Report.Sifen != null && b.Report.Sifen != null ? SifenComparator.Compare(a.Report, b.Report) : null);
    }
    static Dictionary<string, string> Flatten(XElement root, bool ar, Dictionary<string, int> spaces)
    {
        var result = new Dictionary<string, string>();
        string Name(XName name)
        {
            if (name.NamespaceName == "") return name.LocalName;
            spaces.TryAdd(name.NamespaceName, spaces.Count + 1);
            return $"ns{spaces[name.NamespaceName]}:{name.LocalName}";
        }
        void Visit(XElement element, string path)
        {
            foreach (var attr in element.Attributes().Where(a => !a.IsNamespaceDeclaration)) result[path + "/@" + Name(attr.Name)] = attr.Value.Trim();
            var value = string.Concat(element.Nodes().OfType<XText>().Select(t => t.Value)).Trim();
            if (!element.HasElements || value != "") result[path] = value;
            var indexes = new Dictionary<XName, int>();
            foreach (var child in element.Elements())
            {
                int index = indexes[child.Name] = indexes.GetValueOrDefault(child.Name) + 1;
                Visit(child, path + "/" + Name(child.Name) + (index == 1 ? "" : $"[{index}]"));
            }
        }
        var details = ar ? root.Nodes("FECAEDetRequest", "FECAEDetResponse", "FEDetResponse", "ResultGet").ToArray() : [];
        if (details.Length == 0) Visit(root, Name(root.Name));
        else
        {
            var seen = new Dictionary<string, int>();
            foreach (var item in details)
            {
                var id = item.Number();
                if (id.Length > 32 || !id.All(char.IsAsciiDigit)) id = "";
                var index = seen[id] = seen.GetValueOrDefault(id) + 1;
                Visit(item, $"Comprobante {id}" + (index > 1 || id == "" ? $"[{index}]" : ""));
            }
            var copy = new XElement(root);
            var names = details.Select(d => d.Name).ToHashSet(); copy.Descendants().Where(n => names.Contains(n.Name)).Remove();
            if (!details.Contains(root)) Visit(copy, Name(copy.Name));
        }
        return result;
    }
}
