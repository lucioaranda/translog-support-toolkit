using System.Text.Json;
using System.Globalization;
public record Entry(string Code, string Scope, string Level, string Category, string Fields, string Description, int Page);
public record Guide(string Cause, string Recommendation);
public record CatalogData(string Version, string Source, Dictionary<string, Guide> Guides, Entry[] Entries);
public record CatalogItem(Entry Entry, Guide Guide, string Source);
public record VoucherType(string Name, string Group, string Kind, bool Fce);
public record VatRules(DateOnly Available, DateOnly Revision, DateOnly Replacement, DateOnly Funds, Dictionary<int, string> Names, Dictionary<string, int[]> Allowed);
public record AssociationGroup(int[] Types, int[] Targets);
public record AssociationRules(DateOnly Since, AssociationGroup[] Groups, int[] Special, Dictionary<int, int[]> Cancellations);

public class ArcaCatalog
{
    static T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Catalogs", "Argentina", name + ".json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    readonly CatalogData data = Read<CatalogData>("arca-errors");
    public readonly VatRules Vat = Read<VatRules>("vat-conditions");
    public readonly AssociationRules Associations = Read<AssociationRules>("association-rules");
    public readonly Dictionary<int, VoucherType> Types = Read<Dictionary<int, VoucherType>>("voucher-types");
    public string Source(int page) => $"{data.Version} · {data.Source}#page={page}";
    readonly ILookup<string, Entry> index;
    public ArcaCatalog() { index = data.Entries.ToLookup(e => e.Code); }
    public Entry? Lookup(string code, string scope = "CAE", string? level = null)
    {
        var list = index[code].ToList();
        if (list.Count == 1 && list[0].Scope == "General") return list[0];
        var matches = list.Where(e => e.Scope == scope).ToArray();
        return matches.Length == 1 ? matches[0] : matches.Where(e => e.Level == level).ToArray() is [var unique] ? unique : null;
    }
    public string Context(string code, string scope)
    {
        var options = index[code].Select(e => e.Scope).Distinct().Order(StringComparer.Ordinal).ToArray();
        if (options.Length == 0) return "Sin información adicional. Código desconocido en WSFEv1.";
        var state = scope == "Sin servicio" ? "Contexto desconocido" : options.Contains(scope) ? "Código ambiguo" : "Código de otro servicio";
        return $"{state} · {scope}. Revisar ámbito antes de interpretar: {string.Join(", ", options)}.";
    }
    public Guide Guide(Entry entry) => data.Guides[entry.Category];
    public IEnumerable<CatalogItem> Search(string? q)
    {
        var words = (q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var e in data.Entries.OrderBy(e => int.Parse(e.Code)))
        {
            var guide = Guide(e);
            var text = $"{e.Code} {e.Scope} {e.Level} {e.Fields} {e.Category} {e.Description} {guide.Cause} {guide.Recommendation}";
            if (words.All(w => w.All(char.IsAsciiDigit) ? e.Code.StartsWith(w) : CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, w, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0))
                yield return new(e, guide, Source(e.Page));
        }
    }
    public VoucherType? Type(int id, DateOnly? date)
    {
        var type = Types.GetValueOrDefault(id);
        if (type?.Group == "ALEY" && date < Vat.Replacement)
            return type with { Group = "M", Name = type.Name.Split(" A CON LEYENDA")[0] + " M" };
        return type;
    }
}
