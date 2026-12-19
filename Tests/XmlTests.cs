using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Xml.Linq;
using System.Net.Http.Json;
using System.Net;

public class XmlTests : IClassFixture<WebApplicationFactory<Program>>
{
    readonly HttpClient client;
    public XmlTests(WebApplicationFactory<Program> factory) => client = factory.CreateClient();
    async Task<HttpResponseMessage> Post(string xml, string other = null)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(xml), "original", "a.xml");
        if (other != null) form.Add(new StringContent(other), "compared", "b.xml");
        return await client.PostAsync("/api/xml/" + (other == null ? "analyze" : "compare"), form);
    }
    [Theory]
    [InlineData("<a>")]
    [InlineData("<!DOCTYPE r [<!ENTITY x SYSTEM 'file:///nonexistent'>]><r>&x;</r>")]
    [InlineData("<!DOCTYPE a><a/>")]
    public async Task Invalid(string input) => Assert.Equal(HttpStatusCode.BadRequest, (await Post(input)).StatusCode);
    [Fact] public async Task Size() => Assert.Equal(HttpStatusCode.BadRequest, (await Post(new string('x', 2097153))).StatusCode);
    [Fact]
    public async Task Hidden()
    {
        var res = await Post("<r><Token>SECRET</Token><Sign>SECRET</Sign><a password='SECRET'/></r>");
        res.EnsureSuccessStatusCode();
        Assert.DoesNotContain("SECRET", await res.Content.ReadAsStringAsync());
    }
    [Fact] public async Task Swagger() => Assert.Contains("/api/xml/compare", await client.GetStringAsync("/swagger/v1/swagger.json"));
    [Fact]
    public async Task Batch()
    {
        var res = await Post("<FECAESolicitar><FECAEDetRequest><CbteDesde>1</CbteDesde><CondicionIVAReceptorId/></FECAEDetRequest><FECAEDetRequest><CbteDesde>2</CbteDesde></FECAEDetRequest></FECAESolicitar>", "<FECAESolicitarResponse><FECAEDetResponse><CbteDesde>1</CbteDesde><CondicionIVAReceptorId>6</CondicionIVAReceptorId></FECAEDetResponse></FECAESolicitarResponse>");
        var report = await res.Content.ReadFromJsonAsync<Comparison>();
        Assert.Equal(2, report.Original.Issues.Count(i => i.Level == "Error"));
        Assert.Contains(report.Rows, r => r.Status == "Vacío" && r.Compared == "6" && r.Field.Contains("Comprobante 1"));
    }
    static List<Row> Rows(string a, string b, string country = "")
    {
        Document Doc(string value) => new(XElement.Parse(value), new(country, new(), [], ""));
        return Comparator.Compare(Doc(a), Doc(b)).Rows;
    }
    [Fact]
    public void Namespaces()
    {
        Assert.Equal("Igual", Rows("<a:r xmlns:a='urn:x'> 1 </a:r>", "<r xmlns='urn:x'>1</r>").Single().Status);
        Assert.Equal(2, Rows("<r xmlns='urn:a'>1</r>", "<r xmlns='urn:b'>1</r>").Count);
    }
    [Fact] public void Missing() => Assert.Contains(Rows("<a><b>1</b></a>", "<a><c>1</c></a>"), r => r.Status == "Faltante");
    [Fact]
    public void Credit()
    {
        var rows = Rows("<DE Id='123'><dNumIDRec>0</dNumIDRec></DE>", "<DE><dNumIDRec>1</dNumIDRec><dCdCDERef>321</dCdCDERef></DE>", "SIFEN");
        Assert.Contains(rows, r => r.Description.Contains("2441") && r.Status == "Diferente");
        Assert.Contains(rows, r => r.Field == "CDC asociado" && r.Status == "Diferente");
    }
    [Fact]
    public void Amount()
    {
        var report = new Report("", new(), [], "");
        new Chile().Inspect(XElement.Parse("<Totales><MntNeto>100</MntNeto><IVA>19</IVA><MntTotal>120</MntTotal></Totales>"), report);
        Assert.Contains(report.Issues, i => i.Message.Contains("119"));
    }
}
