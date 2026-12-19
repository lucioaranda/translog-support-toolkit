public record ArcaReport(List<ArcaVoucher> Vouchers, List<string> Results);
public record ArcaVoucher(string Number, string Path, Dictionary<string, string> Fields, VoucherType? Type, string? VatName, string[] Allowed, List<Link> Links);
public record Link(string Path, Dictionary<string, string> Fields, string? TypeName);
