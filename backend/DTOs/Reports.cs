public record Issue(string Level, string Message, string? Category = null, string? Number = null, string? Field = null, string? Path = null, string? Value = null, string? Expected = null, string? Code = null, string? Description = null, string? Cause = null, string? Recommendation = null, string? Source = null, string? Origin = null, string? Cdc = null, int? Item = null);
public record Row(string Field, string? Original, string? Compared, string Status, string Description);
public record Report(string Country, Dictionary<string, string> Data, List<Issue> Issues, string Xml) { public DgiReport? Dgi { get; set; } public SiiReport? Sii { get; set; } public SifenReport? Sifen { get; set; } public ArcaReport? Arca { get; set; } }
public record Comparison(Report Original, Report Compared, List<Row> Rows, List<Row>? Fiscal = null);
public class Upload { public required IFormFile Original { get; set; } }
public class Pair : Upload { public required IFormFile Compared { get; set; } }
