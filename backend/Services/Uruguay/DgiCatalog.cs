using System.Text.Json;
public class DgiCatalog
{
    const string Mirror = " · https://github.com/olagopirez/factible/blob/773550dcd0e7641821e7177521b6d627f5f7b9e4/packages/cfe/spec/";
    public const string Schema = "DGI · XSD 1.44.2" + Mirror + "xsd/DGITypes.xsd";
    public const string Format = "Formato CFE 25-2" + Mirror + "Formato_CFE_v25-2.pdf";
    static T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Catalogs", "Uruguay", name + ".json")))!;
    public readonly Dictionary<string, string> Types = Read<Dictionary<string, string>>("document-types");
    readonly CatalogItem[] items = Read<Entry[]>("dgi-errors").Select(e => new CatalogItem(e, Advice(e), e.Page is >= 21 and <= 24 && !e.Scope.StartsWith("Estado") ? $"DGI · Mensajes v19 · 25/11/2025 · https://www.efactura.dgi.gub.uy/files/formato_mensajes_respuesta_v19-pdf?es#page={e.Page}" : Schema)).ToArray();
    static Guide Advice(Entry e) => e.Code switch
    {
        "E03" or "E09" => new("Posible desajuste con la autorización.", "Contrastar RUCEmisor, TipoCFE, Serie y Nro con el CAE original."),
        "E04" or "C04" or "R03" => new("Firma o certificado en revisión.", "Verificar el XML original sin reformatear y la vigencia del certificado."),
        "E10" or "C10" => new("Cotización cuestionada.", "Revisar TpoMoneda y TpoCambio para FchEmis."),
        "E12" or "C12" => new("Referencia no localizada.", "Contrastar TpoDocRef, Serie y NroCFERef con el original."),
        "E05" => new("Formato incompatible.", "Revisar estructura y versión del comprobante."),
        "E02" => new("Posible reenvío.", "Consultar el estado del envío anterior antes de reintentar."),
        _ => new("Consultar el contexto de " + e.Scope, "Contrastar " + e.Fields + " con el acuse original y verificar el identificador antes de reenviar.")
    };
    public static string? Previous(string code) => code switch
    {
        "E03" or "E04" => "También confirmado en Mensajes v18 §4.3. La anotación XSD local difiere.",
        _ => null
    };
    public CatalogItem? Find(string scope, string code) => items.FirstOrDefault(x => x.Entry.Scope == scope && x.Entry.Code == code);
    public IEnumerable<CatalogItem> Search(string? q) => items.Where(i => (q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).All(w => $"{i.Entry} {i.Guide} {i.Source}".Contains(w, StringComparison.OrdinalIgnoreCase))).OrderByDescending(i => i.Entry.Code == q);
}
