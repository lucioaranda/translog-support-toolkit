public abstract class Profile(string country, string markers, string fields) : ICountryAnalyzer
{
    static readonly string[] Labels = ["Tipo", "Emisor", "ID emisor", "Receptor", "ID receptor", "Fecha", "Moneda", "Tipo de cambio", "Impuestos", "Total"];
    public string Country => country;
    public bool Matches(XElement root) => root.Nodes(markers.Split(' ')).Any();
    public virtual void Inspect(XElement root, Report report)
    {
        foreach (var (label, key) in Labels.Zip(fields.Split('|')))
        {
            var value = root.Get(key);
            if (value != "") report.Data[label] = value;
            else if (label is "Tipo" or "Total" or "Fecha") report.Issues.Add(new("Advertencia", $"{label} sin identificar en este formato."));
        }
    }
}
