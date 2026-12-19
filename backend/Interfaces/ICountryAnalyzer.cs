public interface ICountryAnalyzer
{
    string Country { get; }
    bool Matches(XElement root);
    void Inspect(XElement root, Report report);
}
