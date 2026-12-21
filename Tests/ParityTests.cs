using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Http;
using System.Text;
public class ParityTests(WebApplicationFactory<Program> app) : IClassFixture<WebApplicationFactory<Program>>
{
    static string Sample(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../frontend/public/examples", name + ".xml"));
    List<Issue> Issues(string xml)
    {
        using var scope = app.Services.CreateScope();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        return scope.ServiceProvider.GetRequiredService<Analysis>().Read(new FormFile(stream, 0, stream.Length, "original", "test.xml")).Report.Issues;
    }
    static string Range(string series, int start, int end, string tag = "RDU") => $"<{tag}_Item><Serie>{series}</Serie><NroDesde>{start}</NroDesde><NroHasta>{end}</NroHasta></{tag}_Item>";
    static string Group(string data, string type = "111", string name = "Fac") => $"<Rsmn_{name}><TipoComp>{type}</TipoComp><RsmnData>{data}</RsmnData></Rsmn_{name}>";
    List<Issue> Daily(string groups) => Issues("<Reporte><Caratula><FechaResumen>2026-01-01</FechaResumen></Caratula>" + groups + "</Reporte>").Where(i => i.Category == "Reporte").ToList();
    static string Counts(string ranges, string series = "A") => Group($"<CantDocsUtil>4</CantDocsUtil><CantDocsAnulados>1</CantDocsAnulados><CantDocsEmi>3</CantDocsEmi><RngDocsUtil>{ranges}</RngDocsUtil><RngDocsAnulados>{Range(series, 2, 2, "RDA")}</RngDocsAnulados>");
    [Fact] public void Series() => Assert.Empty(Daily(Counts(Range("A", 1, 3) + Range("B", 1, 1))));
    [Fact] public void Inclusive() => Assert.Contains(Daily(Counts(Range("A", 2, 4))), i => i.Field == "CantDocsUtil" && i.Expected == "3" && i.Value == "4");
    [Fact] public void Outside() => Assert.Contains(Daily(Counts(Range("A", 1, 4), "B")), i => i.Field == "RngDocsAnulados");
    [Fact] public void Duplicate() => Assert.Contains(Daily(Counts(Range("A", 1, 2) + Range("A", 2, 3))), i => i.Message.Contains("superpuestos"));
    [Fact] public void Voids() => Assert.Contains(Daily(Counts(Range("A", 1, 4)).Replace("NroHasta>2", "NroHasta>3")), i => i.Field == "CantDocsAnulados" && i.Expected == "2");
    [Fact] public void RepeatedType() => Assert.Contains(Daily(Group("") + Group("")), i => i.Field == "TipoComp");
    [Fact] public void Partial() => Assert.Contains(Daily(Group("<CantDocsUtil>1</CantDocsUtil>")), i => i.Field == "RngDocsUtil" && i.Message.Contains("parcial"));
    [Fact] public void WrongType() => Assert.Contains(Daily(Group("", "211")), i => i.Field == "TipoComp" && i.Expected == "111");
    [Fact] public void Contingency() => Assert.Empty(Daily(Group("<CantCFCEmi>7</CantCFCEmi><CantDocsEmi>0</CantDocsEmi>", "211", "Fac_Cont")));
    [Fact] public void MixedCounts() => Assert.Contains(Daily(Group("<CantCFCEmi>1</CantCFCEmi><CantDocsUtil>7</CantDocsUtil>", "211", "Fac_Cont")), i => i.Expected == "0");
    [Theory]
    [InlineData("2", "10002")]
    [InlineData("0", "10001")]
    public void Batch(string count, string code) => Assert.Contains(Issues(Sample("arca-factura").Replace("CantReg>1", "CantReg>" + count)), i => i.Code == code && i.Field == "CantReg");
    [Fact] public void NoTrust() => Assert.Contains(Issues(Sample("cl-ted")), i => i.Field == "FRMA" && i.Message.Contains("indeterminada"));
    [Fact] public void BadAuthority() => Assert.Contains(Issues(Sample("cl-ted").Replace("AA==</FRMA>", "?</FRMA>")), i => i.Field == "FRMA" && i.Level == "Error");
    [Fact] public void DuplicateSignature() => Assert.Contains(Issues(Sample("cl-ted").Replace("</TED>", "<FRMT>AA==</FRMT></TED>")), i => i.Field == "FRMT" && i.Message.Contains("ambigua"));
    [Fact] public void AmbiguousHistory() => Assert.Contains(Issues("<rProtDe><dFecProc>2024-01-01T00:00:00</dFecProc><dFecProc>2025-01-01T00:00:00</dFecProc><dCodRes>1321</dCodRes></rProtDe>"), i => i.Code == "1321" && i.Source == null && i.Description.Contains("ambigua"));
    [Fact] public void NoExpansion() => Assert.Contains(Daily(Counts(Range("ZZ", 1, 9999999), "ZZ")), i => i.Field == "CantDocsUtil" && i.Expected == "9999999");
    [Fact] public void Adjacent() => Assert.Empty(Daily(Counts(Range("A", 3, 4) + Range("A", 1, 2))));
    [Fact] public void NoHistoricalGuess() => Assert.DoesNotContain(Daily(Group("<CantCFCEmi>1</CantCFCEmi>", "201", "Tck_Cont")), i => i.Field == "CantDocsUtil");
    [Fact] public void Zero() => Assert.Empty(Daily(Group("<CantDocsUtil>0</CantDocsUtil><CantDocsEmi>0</CantDocsEmi><CantDocsAnulados>0</CantDocsAnulados>")));
    [Fact] public void PartialHeader() => Assert.Contains(Issues(Sample("arca-factura").Replace("<CantReg>1</CantReg>", "")), i => i.Field == "CantReg" && i.Level == "Advertencia" && i.Code == null);
    [Fact]
    public void PublishedGroupsMatchLocalSchema()
    {
        var schema = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, "../../../../backend/Schemas/Uruguay/ReporteDiarioCFE.xsd"));
        System.Xml.Linq.XNamespace xs = "http://www.w3.org/2001/XMLSchema";
        var groups = schema.Descendants(xs + "element").Where(x => ((string)x.Attribute("name"))?.StartsWith("Rsmn_") == true).ToArray();
        Assert.Equal(42, groups.Length);
        foreach (var group in groups)
        {
            var name = group.Attribute("name").Value;
            var type = group.Descendants(xs + "enumeration").Single().Attribute("value").Value;
            var data = type.StartsWith('2') ? "<CantCFCEmi>3</CantCFCEmi>" : "<CantDocsUtil>0</CantDocsUtil><CantDocsEmi>0</CantDocsEmi><CantDocsAnulados>0</CantDocsAnulados>";
            Assert.Empty(Daily(Group(data, type, name[5..])));
        }
    }
    [Theory]
    [InlineData("AAA", 1, 2, "Serie")]
    [InlineData("A", 0, 2, "NroDesde")]
    [InlineData("AB", 1, 10000000, "NroHasta")]
    public void InvalidBounds(string series, int first, int last, string field) => Assert.Contains(Daily(Counts(Range(series, first, last))), i => i.Field == field && i.Level == "Advertencia");
}
