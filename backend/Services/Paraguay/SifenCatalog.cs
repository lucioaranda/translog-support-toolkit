using System.Globalization;
using System.Text.Json;

public class SifenCatalog
{
    record Publication(string Version, string Url, string? Production);
    record PublishedEntry(string Code, string Scope, string Level, string Category, string Fields, string Description, int Page, int Source);
    record Registry(Dictionary<int, Publication> Sources, PublishedEntry[] Entries);
    readonly Registry data = JsonSerializer.Deserialize<Registry>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Catalogs", "Paraguay", "sifen-errors.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    readonly CatalogItem[] items;
    public SifenCatalog()
    {
        items = data.Entries.Select(e => new CatalogItem(new(e.Code, e.Scope, e.Level, e.Category, e.Fields, e.Description, e.Page), Advice(e), Source(e.Page, e.Source))).ToArray();
    }
    public string Source(int page, int id = 1)
    {
        var s = data.Sources[id]; var production = s.Production == null ? "" : " · Producción " + s.Production; return $"{s.Version}{production} · {s.Url}#page={page}";
    }
    static Guide Advice(PublishedEntry e) => e.Code switch
    {
        _ when e.Scope.Contains("Histórico") => new("La nota técnica excluyó esta validación.", "Verificar la fecha de la respuesta y la versión del servicio antes de modificar el DE."),
        "2441" => new("La nota puede identificar a otro receptor.", "Contrastar dCdCDERef con DE/@Id, luego RUC, DV o tipo y número de identidad. Revisar si hubo nominación."),
        "2439" or "2443" => new("La referencia puede pertenecer a otro emisor.", "Contrastar el RUC del original y, en caso de fusión, dRucFus."),
        "0361" or "0300" or "0362" => new("Resultado del lote, sin autorización individual implícita.", "Consultar el resultado de cada CDC con el protocolo del lote."),
        _ when e.Level == "Información" => new("Resultado informado por el servicio.", "Conservar el protocolo y verificar el estado individual."),
        _ => e.Category switch
        {
            "CDC" or "CDC y firma" => new("El identificador puede diferir de la cabecera o estar repetido.", "Reconstruir los componentes del CDC y comprobar el DV antes de firmar."),
            "Timbrado y numeración" => new("La serie o el punto de expedición pueden no estar habilitados.", "Contrastar fecha de emisión, establecimiento y punto con la constancia de timbrado."),
            "IVA" or "Importes e impuestos" or "Precios y descuentos" => new("Puede haber una diferencia en la base, descuentos o redondeos.", "Recalcular cada ítem con precisión decimal y agrupar por tasa antes de totalizar."),
            "Emisor y RUC" or "Receptor e identificación" => new("El identificador puede ser incompatible con la naturaleza del contribuyente.", "Contrastar la identificación y el DV con la constancia y revisar la operación."),
            "Documentos asociados" or "Notas de crédito y débito" => new("La referencia puede ser incompleta o incompatible.", "Verificar el tipo de asociación, el original y su saldo disponible."),
            "Eventos" => new("El estado previo o los datos del evento pueden impedir el registro.", "Revisar CDC, secuencia de eventos, firmante y plazos del trámite."),
            "Código QR" or "Firma digital" or "Firma digital y certificado" => new("Puede haber diferencias con el contenido firmado o la vigencia del certificado.", "Verificar el XML original, las fechas y la configuración de firma en el emisor."),
            _ => new($"Revisar posibles inconsistencias de {e.Category.ToLowerInvariant()} en {e.Scope}.", $"Contrastar {e.Fields} con el contexto y la versión de la tabla oficial antes de reenviar.")
        }
    };
    public CatalogItem? Lookup(string? code)
    {
        if (code is null or "2416" or "2419" or "0421") return null;
        var group = items.Where(x => x.Entry.Code == code).ToList();
        return group.LastOrDefault();
    }
    public IEnumerable<CatalogItem> Search(string? q)
    {
        var words = (q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var item in items)
        {
            var e = item.Entry;
            var text = $"{e.Scope} {e.Category} {e.Fields} {e.Description} {item.Guide.Cause} {item.Guide.Recommendation}";
            if (words.All(w => w.All(char.IsAsciiDigit) ? e.Code.StartsWith(w) : CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, w, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)) yield return item;
        }
    }
}
