using System.Text.Json;
public class SiiCatalog
{
    public const string Base = "https://www.sii.cl/factura_electronica/factura_mercado/";
    public const string BaseBoleta = "Formato boletas 4.2 · " + Base + "formato_boleta_electronica.pdf";
    public const string Format = "Formato DTE 2.2 · " + Base + "formato_dte.pdf";
    public const string Stamp = "Instructivo de emisión · " + Base + "instructivo_emision.pdf#page=19";
    readonly List<CatalogItem> items = [];
    public SiiCatalog()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Catalogs", "Chile", "sii-errors.json")));
        foreach (var row in json.RootElement.EnumerateArray())
        {
            var e = row.Deserialize<Entry>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            string src = row.GetProperty("source").GetString()!;
            var guide = e.Code switch
            {
                "0" when e.Scope == "Recepción técnica" => new Guide("Archivo recibido.", "Conservar TRACKID y consultar el resultado individual de cada DTE."),
                "RSC" => new Guide("Estructura incompatible con el esquema.", "Validar orden, versión y namespace con el XSD del envío."),
                "RFR" => new Guide("El contenido firmado pudo cambiar.", "Revisar Signature, referencia a SetDTE y certificado en el original."),
                "RCT" => new Guide("Inconsistencia en Caratula.", "Contrastar RutEmisor, RutEnvia y SubTotDTE."),
                "EPR" or "PDR" => new Guide("Estado del envío completo.", "Consultar por Track ID y revisar los resultados individuales."),
                "001" or "002" => new Guide("Sesión de consulta vencida.", "Renovar la autenticación en el sistema de origen sin compartir tokens."),
                _ => new Guide(e.Level == "Error" ? "Revisar la glosa de " + e.Scope + "." : "Estado informado por " + e.Scope + ".", "Contrastar " + e.Fields + " con el comprobante y la sección citada antes de reenviar.")
            };
            items.Add(new(e, guide, $"{src} {(src == "envio" ? "1.5" : src == "formato_ic" ? "1.0" : "1.10")} · {Base}{src}.pdf#page={e.Page}"));
        }
    }
    public string Query(string code)
    {
        var up = Find("QueryEstUp", code) != null;
        var dte = Find("QueryEstDte", code) != null;
        return up == dte ? "Consulta sin servicio identificado" : up ? "QueryEstUp" : "QueryEstDte";
    }
    public CatalogItem? Find(string scope, string code) => items.FirstOrDefault(i => i.Entry.Scope == scope && i.Entry.Code == code);
    public IEnumerable<CatalogItem> Search(string? q) => items.Where(i => (q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).All(w => $"{i.Entry} {i.Guide}".Contains(w, StringComparison.OrdinalIgnoreCase))).OrderByDescending(i => i.Entry.Code == q?.Trim());
}
