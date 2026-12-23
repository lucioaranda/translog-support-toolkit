using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Xml.Linq;

public class ArgentinaTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    static readonly ArcaCatalog Catalog = new();
    readonly HttpClient client = factory.CreateClient();
    static string Detail(string content, int number = 8, string date = "20261215") => $"<FECAEDetRequest><CbteDesde>{number}</CbteDesde><CbteFch>{date}</CbteFch>{content}</FECAEDetRequest>";
    static string Batch(int type, string details) => $"<FECAESolicitar xmlns='urn:test'><FeCAEReq><FeCabReq><CbteTipo>{type}</CbteTipo><PtoVta>2</PtoVta></FeCabReq><FeDetReq>{details}</FeDetReq></FeCAEReq></FECAESolicitar>";
    static string Vat(string value) => $"<CondicionIVAReceptorId>{value}</CondicionIVAReceptorId>";
    static string Link(int type = 1, int point = 2, int number = 4, string extra = "") => $"<CbteAsoc><Tipo>{type}</Tipo><PtoVta>{point}</PtoVta><Nro>{number}</Nro>{extra}</CbteAsoc>";
    static string Links(string content) => "<CbtesAsoc>" + content + "</CbtesAsoc>";
    static Report Read(string input)
    {
        var r = new Report("Argentina · ARCA", new(), [], input);
        new Argentina(Catalog).Inspect(XElement.Parse(input), r); return r;
    }
    async Task<HttpResponseMessage> Send(string input, string other = null)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(input), "original", "a.xml");
        if (other != null) form.Add(new StringContent(other), "compared", "b.xml");
        return await client.PostAsync("/api/xml/" + (other == null ? "analyze" : "compare"), form);
    }
    [Theory]
    [InlineData("10243", "10243")]
    [InlineData("condicionivaReceptorId", "10242")]
    [InlineData("numeracion de comprobantes", "10016")]
    [InlineData("no se corresponden token", "600")]
    [InlineData("asociados", "10040")]
    public async Task Search(string q, string code)
    {
        var result = await client.GetFromJsonAsync<CatalogItem[]>("/api/arca/errors?q=" + Uri.EscapeDataString(q));
        Assert.Contains(result, r => r.Entry.Code == code && r.Source.Contains("#page=") && r.Guide.Recommendation.Length > 0);
    }
    [Fact]
    public void Scope()
    {
        Assert.NotEqual(Catalog.Lookup("10000", "CAE").Description, Catalog.Lookup("10000", "CAEA").Description);
        Assert.Null(Catalog.Lookup("99999"));
        Assert.True(Catalog.Search("").Select(e => e.Entry.Code).Distinct().Count() >= 496);
    }
    [Fact]
    public async Task Partial()
    {
        var xml = "<FECAESolicitarResult xmlns='urn:test'><FeCabResp><PtoVta>2</PtoVta><Resultado>P</Resultado></FeCabResp><FeDetResp><FECAEDetResponse><CbteDesde>1</CbteDesde><Resultado>A</Resultado><CAE>123</CAE><CAEFchVto>20261228</CAEFchVto><Observaciones><Obs><Code>10245</Code><Msg>Aviso de prueba</Msg></Obs></Observaciones></FECAEDetResponse><FECAEDetResponse><CbteDesde>2</CbteDesde><Resultado>R</Resultado></FECAEDetResponse></FeDetResp><Errors><Err><Code>600</Code><Msg>Error conocido</Msg></Err><Err><Code>99999</Code><Msg>Mensaje original</Msg></Err></Errors><Events><Evt><Code>600</Code><Msg>Evento</Msg></Evt></Events></FECAESolicitarResult>";
        var r = await (await Send(xml)).Content.ReadFromJsonAsync<Report>();
        Assert.Equal("P", r.Arca.Results.Single());
        Assert.Equal(["A", "R"], r.Arca.Vouchers.Select(v => v.Fields["Resultado"]));
        Assert.Equal("123", r.Arca.Vouchers[0].Fields["CAE"]);
        Assert.Equal("20261228", r.Arca.Vouchers[0].Fields["CAEFchVto"]);
        Assert.All(r.Arca.Vouchers, x => Assert.Equal("2", x.Fields["PtoVta"]));
        Assert.Equal(2, r.Issues.Count(x => x.Level == "Error"));
        Assert.Contains(r.Issues, x => x.Level == "Observación" && x.Number == "1" && x.Code == "10245");
        Assert.Contains(r.Issues, x => x.Level == "Evento" && x.Source == null);
        Assert.Contains(r.Issues, x => x.Message == "Mensaje original" && x.Description.Contains("Sin información"));
        Assert.Contains(r.Issues, x => x.Code == "600" && x.Source != null);
    }
    [Fact]
    public async Task Redacted()
    {
        string xml = "<FECAESolicitar><Auth><Token>SECRET</Token><Sign>SECRET</Sign></Auth><Err><Code>600</Code><Msg>Token=SECRET</Msg></Err><Signature>SECRET</Signature></FECAESolicitar>";
        var res = await Send(xml, xml); res.EnsureSuccessStatusCode();
        Assert.DoesNotContain("SECRET", await res.Content.ReadAsStringAsync());
    }
    [Theory]
    [InlineData(1, "6", "20261201", null)]
    [InlineData(6, "5", "20261201", null)]
    [InlineData(11, "16", "20261201", null)]
    [InlineData(49, "5", "20261201", null)]
    [InlineData(4, "1", "20261201", null)]
    [InlineData(1, "5", "20261201", "10243")]
    [InlineData(1, "99", "20261201", "10242")]
    [InlineData(1, null, "20261201", "10246")]
    [InlineData(1, "", "20261201", "10246")]
    [InlineData(1, null, "20250405", null)]
    [InlineData(1, null, "20250406", "10245")]
    [InlineData(51, "5", "20251011", "10243")]
    [InlineData(211, "6", "20261215", null)]
    public void VatRules(int type, string value, string date, string code)
    {
        var r = Read(Batch(type, Detail((value == null ? "" : Vat(value)) + "<MonId>PES</MonId><MonCotiz>1</MonCotiz>", date: date)));
        Assert.Equal(code, r.Issues.SingleOrDefault(x => x.Code != null)?.Code);
        if (type == 51) Assert.Equal("M", r.Arca.Vouchers.Single().Type.Group);
        if (code == null) Assert.DoesNotContain(r.Issues, x => x.Level == "Error");
    }
    [Fact]
    public void RequiredRecipientType()
    {
        var missing = Read(Batch(1, Detail(Vat("1"))));
        Assert.Contains(missing.Issues, x => x.Field == "DocTipo" && x.Kind == Diagnosis.Missing && x.Expected == "80");
        var present = Read(Batch(1, Detail(Vat("1") + "<DocTipo>80</DocTipo>")));
        Assert.DoesNotContain(present.Issues, x => x.Field == "DocTipo");
    }
    [Fact]
    public void Isolation()
    {
        var r = Read(Batch(1, Detail(Vat("X")) + Detail(Vat("1"), 9) + Detail("", 10)));
        Assert.Equal(2, r.Issues.Count(i => i.Level == "Error"));
        Assert.Contains(r.Issues, i => i.Value == "X" && i.Number == "8");
        Assert.Contains(r.Issues, i => i.Number == "10" && i.Code == "10246");
    }
    [Fact]
    public void Fund()
    {
        var r = Read(Batch(6, Detail(Vat("5") + "<DocTipo>31</DocTipo><DocNro>12345</DocNro>")));
        Assert.Contains(r.Issues, x => x.Code == "10271"); Assert.Contains(r.Issues, x => x.Code == "10272");
    }
    [Theory]
    [InlineData(3, 1, 2, 4, null)]
    [InlineData(2, 1, 2, 4, null)]
    [InlineData(8, 6, 2, 4, null)]
    [InlineData(13, 11, 2, 4, null)]
    [InlineData(52, 51, 2, 4, null)]
    [InlineData(3, 6, 2, 4, "10040")]
    [InlineData(3, 1, 0, 4, "10058")]
    [InlineData(3, 1, 2, 99999999, "10059")]
    [InlineData(3, 3, 2, 8, "10060")]
    [InlineData(203, 201, 2, 4, "10151")]
    public void Association(int type, int target, int point, int number, string code)
    {
        var r = Read(Batch(type, Detail(Links(Link(target, point, number)))));
        var items = r.Issues.Where(x => x.Category == "Comprobantes asociados");
        if (code == null) Assert.Equal("Correcto", items.Single().Level);
        else Assert.Contains(items, x => x.Code == code);
    }
    [Fact]
    public void DuplicatedAndBadCuit()
    {
        var r = Read(Batch(2, Detail(Links(Link() + Link(extra: "<Cuit>00000000001</Cuit>")))));
        Assert.Contains(r.Issues, x => x.Code == "10060");
        Assert.Contains(r.Issues, x => x.Field == "Cuit" && x.Level == "Advertencia");
    }
    [Theory]
    [InlineData(2, "20261201", "20261212", null)]
    [InlineData(7, "20261212", "20261201", "10207")]
    [InlineData(13, "20260230", "20261201", "10204")]
    [InlineData(3, "20261201", "20261220", "10208")]
    [InlineData(1, "20261201", "20261212", "10198")]
    [InlineData(202, "20261201", "20261212", "10196")]
    public void Period(int type, string a, string b, string code)
    {
        var r = Read(Batch(type, Detail($"<PeriodoAsoc><FchDesde>{a}</FchDesde><FchHasta>{b}</FchHasta></PeriodoAsoc>")));
        var items = r.Issues.Where(x => x.Category == "Comprobantes asociados");
        if (code == null) Assert.Equal("Correcto", items.Single().Level);
        else Assert.Contains(items, x => x.Code == code);
    }
    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(3, false)]
    public async Task Compare(int type, bool reverse)
    {
        var f = Batch(1, Detail(Vat("1") + "<ImpTotal>100</ImpTotal>", 4));
        var n = Batch(type, Detail(Vat("1") + Links(Link()) + "<ImpTotal>40</ImpTotal>"));
        var r = await (await Send(reverse ? n : f, reverse ? f : n)).Content.ReadFromJsonAsync<Comparison>();
        Assert.Contains(r.Rows, x => x.Field.Contains("Asociado/Nro") && x.Status == "Igual");
        Assert.Contains(r.Rows, x => x.Description.Contains("parcial") && x.Status == "Revisar" && x.Original == (reverse ? "40" : "100"));
    }
    [Fact]
    public async Task IncorrectReference()
    {
        var r = await (await Send(Batch(1, Detail("", 4)), Batch(3, Detail(Links(Link(number: 10)))))).Content.ReadFromJsonAsync<Comparison>();
        Assert.Contains(r.Rows, x => x.Field.Contains("Asociado/Nro") && x.Status == "Revisar");
    }
    [Theory]
    [InlineData("121.01", false)]
    [InlineData("121.10", true)]
    public void Amount(string total, bool mismatch)
    {
        var r = Read(Batch(1, Detail($"<ImpTotal>{total}</ImpTotal><ImpNeto>100</ImpNeto><ImpIVA>21</ImpIVA><ImpTrib>0</ImpTrib><ImpOpEx>0</ImpOpEx><ImpTotConc>0</ImpTotConc><Iva><AlicIva><Importe>20</Importe><BaseImp>99</BaseImp></AlicIva></Iva><Tributos><Tributo><Importe>1</Importe></Tributo></Tributos>")));
        Assert.Equal(mismatch, r.Issues.Any(x => x.Code == "10048"));
        foreach (string c in new[] { "10023", "10029", "10061" }) Assert.Contains(r.Issues, x => x.Code == c);
    }
    [Theory]
    [InlineData("<rDE><dNumIDRec>0</dNumIDRec></rDE>", "SIFEN")]
    [InlineData("<DTE><TipoDTE>33</TipoDTE></DTE>", "SII")]
    [InlineData("<CFE><TipoCFE>111</TipoCFE></CFE>", "DGI")]
    public async Task Regression(string xml, string country)
    {
        var r = await (await Send(xml)).Content.ReadFromJsonAsync<Report>();
        Assert.Contains(country, r.Country); Assert.Null(r.Arca);
    }
    [Theory]
    [InlineData(3, "", "10197")]
    [InlineData(202, "", "10153")]
    [InlineData(2, "<CbtesAsoc/>", "10062")]
    [InlineData(3, "<CbtesAsoc><CbteAsoc/></CbtesAsoc>", "10057")]
    [InlineData(2, "<PeriodoAsoc><FchDesde>20261201</FchDesde></PeriodoAsoc>", "10203")]
    [InlineData(3, "<ImpNeto>-1</ImpNeto>", "10045")]
    public void Required(int type, string extra, string expected)
    {
        var r = Read(Batch(type, Detail(Vat("6") + extra)));
        Assert.Contains(r.Issues, x => x.Code == expected && x.Source != null && x.Recommendation != null);
    }
    [Theory]
    [InlineData("S", 201, "10183")]
    [InlineData("N", 203, "10157")]
    [InlineData("N", 201, "10159")]
    public void Fce(string cancel, int target, string code)
    {
        var r = Read(Batch(202, Detail($"<Opcionales><Opcional><Id>22</Id><Valor>{cancel}</Valor></Opcional></Opcionales>" + Links(Link(target, extra: "<CbteFch>20261216</CbteFch>")))));
        Assert.Contains(r.Issues, x => x.Code == code);
    }
    [Fact]
    public async Task SentValue()
    {
        var xml = "<FECAESolicitarResult><FeDetResp><FEDetResponse><CbteDesde>8</CbteDesde><Obs><Observaciones><Code>10243</Code><Msg>Ejemplo</Msg></Observaciones></Obs></FEDetResponse></FeDetResp></FECAESolicitarResult>";
        var pair = await (await Send(Batch(1, Detail(Vat("5")) + Detail(Vat("1"), 9)), xml)).Content.ReadFromJsonAsync<Comparison>();
        Assert.Contains(pair.Compared.Issues, x => x.Code == "10243" && x.Value == "CondicionIVAReceptorId=5");
    }
    [Fact]
    public async Task UnknownEvent()
    {
        var r = await (await Send("<Events><Evt><Code>99999</Code><Msg>Novedad</Msg></Evt></Events>")).Content.ReadFromJsonAsync<Report>();
        Assert.Contains(r.Issues, x => x.Level == "Evento" && x.Message == "Novedad" && x.Code == "99999");
    }
    [Fact]
    public void ResponseWithoutVat()
    {
        var r = Read("<FECAEDetResponse><Resultado>A</Resultado></FECAEDetResponse>");
        Assert.Empty(r.Issues);
        Assert.Empty(r.Arca.Results);
    }
}
