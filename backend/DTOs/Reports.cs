public record Issue(string Level, string Message);
public record Row(string Field, string? Original, string? Compared, string Status, string Description);
public record Report(string Country, Dictionary<string, string> Data, List<Issue> Issues, string Xml);
public record Comparison(Report Original, Report Compared, List<Row> Rows);
public class Upload { public required IFormFile Original { get; set; } }
public class Pair : Upload { public required IFormFile Compared { get; set; } }
