public interface ICountryAnalyzer
{
    string CountryCode { get; }
    string Authority { get; }
    string XmlNamespace { get; }
    bool Strong(XElement root, HashSet<string> names);
    List<Row>? CompareFiscal(Document left, Document right) => null;
    string Country { get; }
    bool Matches(XElement root);
    void Inspect(XElement root, Report report);
}
