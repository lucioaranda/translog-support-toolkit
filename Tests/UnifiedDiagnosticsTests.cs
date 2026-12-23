#nullable enable
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class UnifiedDiagnosticsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    readonly HttpClient client = factory.CreateClient();
    static XElement Sample(string prefix) => Fixture(prefix + "-factura");
    static XElement Fixture(string prefix) => XElement.Load(Path.Combine(AppContext.BaseDirectory, "../../../../frontend/public/examples", prefix + ".xml"));
    static XElement Find(XElement root, string name) => root.Descendants().First(n => n.Name.LocalName == name);
    async Task<T> Post<T>(XElement a, XElement? b = null)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(a.ToString()), "original", "a.xml");
        if (b != null) form.Add(new StringContent(b.ToString()), "compared", "b.xml");
        using var response = await client.PostAsync("/api/xml/" + (b == null ? "analyze" : "compare"), form);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    [Theory]
    [InlineData("arca", "AR", "ARCA", "CondicionIVAReceptorId")]
    [InlineData("cl", "CL", "SII", "FchEmis")]
    [InlineData("py", "PY", "SIFEN", "dEst")]
    [InlineData("uy", "UY", "DGI", "FchEmis")]
    public async Task Contract(string prefix, string country, string authority, string field)
    {
        foreach (var (value, kind) in new[] { ((string?)null, Diagnosis.Missing), ("", Diagnosis.Empty), ("abc", Diagnosis.Format) })
        {
            var xml = Sample(prefix);
            var node = Find(xml, field);
            if (value == null) node.Remove();
            else node.Value = value;
            var report = await Post<JsonElement>(xml);
            Assert.Equal(country, report.GetProperty("countryCode").GetString());
            Assert.Equal(authority, report.GetProperty("authority").GetString());
            Assert.Equal(JsonValueKind.Object, report.GetProperty(authority.ToLowerInvariant()).ValueKind);
            foreach (var name in new[] { "country", "xml", "data" }) Assert.True(report.TryGetProperty(name, out _));
            var issue = Assert.Single(report.GetProperty("issues").EnumerateArray(), x => x.GetProperty("field").GetString() == field && x.GetProperty("kind").GetString() == kind);
            string? Get(string name) => issue.GetProperty(name).GetString();
            Assert.Equal(country, Get("countryCode"));
            Assert.Equal("blocker", Get("disposition"));
            Assert.Equal(authority, Get("authority"));
            Assert.Equal(authority + "." + kind + "." + field + (Get("code") == null ? "" : "." + Get("code")), Get("ruleId"));
            Assert.EndsWith("/" + field, Get("path"));
            Assert.Equal(prefix == "uy" ? "warning" : "error", Get("severity"));
            Assert.False(string.IsNullOrWhiteSpace(Get("recommendation")));
            Assert.False(string.IsNullOrWhiteSpace(Get("message")));
            Assert.Null(Get("databaseField"));
            Assert.Null(Get("translogLocation"));
        }
        var original = Sample(prefix);
        var comparison = await Post<Comparison>(original, original);
        Assert.NotEmpty(comparison.Rows);
        Assert.Equal(prefix != "arca", comparison.Fiscal != null);
    }

    [Fact]
    public async Task SeparateEvidenceAndSeverity()
    {
        var xml = Sample("arca");
        Find(xml, "ImpTotal").Value = "200";
        Find(xml, "CondicionIVAReceptorId").Value = "4";
        Find(xml, "MonId").Value = "DOL";
        var issues = (await Post<Report>(xml)).Issues;
        Assert.Contains(issues, i => i.Kind == Diagnosis.Amount && i.Disposition == "blocker" && i.Severity == "warning" && i.Expected == "242" && i.Value == "200");
        Assert.Contains(issues, i => i.Kind == Diagnosis.Conflict && i.Code == "10243");
        Assert.Contains(issues, i => i.Kind == Diagnosis.Review && i.Disposition == "unverified" && i.Field == "MonCotiz");
        Assert.DoesNotContain(issues, i => i.Severity == "error" && i.Field is "MonId" or "MonCotiz");
        Find(xml, "CondicionIVAReceptorId").Value = "999";
        Find(xml, "MonCotiz").Value = "";
        issues = (await Post<Report>(xml)).Issues;
        Assert.Contains(issues, i => i.Kind == Diagnosis.Invalid && i.Code == "10242");
        Assert.Equal(Diagnosis.Empty, Assert.Single(issues, i => i.Field == "MonCotiz").Kind);
    }

    [Fact]
    public async Task SwaggerIsAdditive()
    {
        var api = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var schema = api.GetProperty("components").GetProperty("schemas").GetProperty("Issue").GetProperty("properties");
        foreach (var name in "level message field path expected value source recommendation ruleId severity disposition kind countryCode authority translogLocation databaseField".Split())
            Assert.True(schema.TryGetProperty(name, out _), name);
    }

    static XElement Cfe(params (string Line, string Product, string Amount)[] lines)
    {
        var xml = Sample("uy");
        var detail = Find(xml, "Detalle");
        detail.ReplaceNodes(lines.Select(l => new XElement("Item", l.Line == "" ? null : new XElement("NroLinDet", l.Line),
            l.Product == "" ? null : new XElement("CodItem", new XElement("TpoCod", "INT"), new XElement("Cod", l.Product)),
            new XElement("NomItem", "001"), new XElement("MontoItem", l.Amount))));
        return xml;
    }

    [Theory]
    [InlineData("A", "B")]
    [InlineData("", "")]
    public async Task ReorderAndScale(string first, string second)
    {
        var a = Cfe(("1", first, "100"), ("2", second, "50"));
        var b = Cfe(("2", second, "50.00"), ("1", first, "100.00"));
        Find(b, "MntTotal").Value = "122.00";
        var result = await Post<Comparison>(a, b);
        Assert.Contains(result.Rows, r => r.Status == "Diferente" && r.Field.EndsWith("/MontoItem"));
        Assert.All(result.Fiscal!.Where(r => r.Status != "Vinculado"), r => Assert.Equal("Igual", r.Status));
        Assert.Contains(result.Fiscal!, r => r.Original == "100" && r.Compared == "100.00");
        Find(b, "MontoItem").Value = "50.01";
        Find(b, "NomItem").Value = "1";
        var fiscal = (await Post<Comparison>(a, b)).Fiscal!;
        Assert.Contains(fiscal, r => r.Original == "50" && r.Compared == "50.01" && r.Status == "Diferente");
        Assert.Contains(fiscal, r => r.Original == "001" && r.Compared == "1" && r.Status == "Diferente");
    }

    [Theory]
    [InlineData("1", "A")]
    [InlineData("1", "")]
    [InlineData("", "")]
    public async Task MultiplicityWithoutPairing(string line, string product)
    {
        var a = Cfe((line, product, "5"), (line, product, "7"));
        var b = Cfe((line, product, "7"));
        var fiscal = (await Post<Comparison>(a, b)).Fiscal!;
        Assert.Contains(fiscal, r => r.Status == "Ambiguo" && r.Original == "2" && r.Compared == "1");
        var amounts = fiscal.Where(r => r.Field.EndsWith("MontoItem")).ToArray();
        Assert.Equal(3, amounts.Length);
        Assert.All(amounts, r => Assert.True((r.Original == null) != (r.Compared == null)));
    }

    [Fact]
    public async Task CodesAndPrecisionStayDistinct()
    {
        var a = Cfe(("1", "01", "2"), ("2", "B", "2"));
        var b = Cfe(("1", "1", "2"), ("2", "B", "2.000000000000000000000000000001"));
        var fiscal = (await Post<Comparison>(a, b)).Fiscal!;
        Assert.Contains(fiscal, r => r.Original == "01" && r.Status == "Faltante");
        Assert.Contains(fiscal, r => r.Compared == "1" && r.Status == "Adicional");
        Assert.Contains(fiscal, r => r.Field.EndsWith("MontoItem") && r.Status == "Diferente");
    }

    [Fact]
    public async Task GlobalReferenceRequiresReview()
    {
        var note = XElement.Load(Path.Combine(AppContext.BaseDirectory, "../../../../frontend/public/examples/uy-global.xml"));
        var result = await Post<Comparison>(Sample("uy"), note);
        Assert.DoesNotContain(result.Fiscal!, r => r.Status == "Vinculado");
        Assert.Contains(result.Fiscal!, r => r.Status == "Revisión manual" && r.Field.StartsWith("Referencia"));
    }

    [Fact]
    public async Task ProductSurvivesRenumbering()
    {
        var a = Cfe(("1", "P1", "10"), ("2", "P2", "20"));
        var b = Cfe(("1", "P2", "20"), ("2", "P1", "10"));
        var fiscal = (await Post<Comparison>(a, b)).Fiscal!;
        Assert.Equal(2, fiscal.Count(r => r.Field.EndsWith("MontoItem") && r.Status == "Igual"));
        Assert.Equal(2, fiscal.Count(r => r.Field.EndsWith("NroLinDet") && r.Status == "Diferente"));
    }

    [Fact]
    public void StableDispatch()
    {
        var profile = new Uruguay(new DgiCatalog());
        Document Read(string label)
        {
            var xml = Sample("uy");
            var report = new Report(label, new(), [], xml.ToString());
            profile.Inspect(xml, report);
            Diagnosis.Complete(report, profile);
            return new(xml, report) { Profile = profile };
        }
        var result = Comparator.Compare(Read("Primer rótulo"), Read("Otro idioma"));
        Assert.Contains(result.Fiscal!, r => r.Status == "Vinculado");
        Assert.DoesNotContain(result.Rows, r => r.Field == "Identificación");
    }

    [Theory]
    [InlineData("cl-rechazo", "RSC")]
    [InlineData("uy-rechazado", "E04")]
    [InlineData("py-rechazo", "2441")]
    [InlineData(null, null)]
    public async Task ResponseIsNotCurrentBlocker(string? name, string? code)
    {
        var xml = name == null ? XElement.Parse("<FECAESolicitarResult><FeCabResp><Resultado>R</Resultado></FeCabResp></FECAESolicitarResult>") : Fixture(name);
        var report = await Post<Report>(xml);
        Assert.True(report.AnalysisIncomplete);
        Assert.Contains(report.Issues, i => i.Code == code && i.Kind == Diagnosis.Reported && i.Disposition == "rejection");
        Assert.DoesNotContain(report.Issues, i => i.Disposition == "blocker");
    }

    [Fact]
    public async Task ExportContractAndExternalRate()
    {
        var xml = Fixture("arca-exportacion");
        var rate = Find(xml, "Moneda_ctz");
        foreach (var value in new[] { "2.50", "abc", null })
        {
            if (value == null) rate.Remove(); else rate.Value = value;
            var report = await Post<Report>(xml);
            Assert.Equal("WSFEXv1", report.Service);
            Assert.True(report.AnalysisIncomplete);
            Assert.Contains(report.Issues, i => i.Field == "Moneda_ctz" && i.Disposition == "unverified");
            Assert.Equal(value == "abc", report.Issues.Any(i => i.Disposition == "blocker" && i.Field == "Moneda_ctz"));
        }
        Find(xml, "Id").Remove();
        Assert.Contains((await Post<Report>(xml)).Issues, i => i.Field == "Id" && i.Kind == Diagnosis.Missing && i.Disposition == "blocker");
    }

    [Theory]
    [InlineData("PtoVta", "10004")]
    [InlineData("CbteTipo", "10006")]
    [InlineData("CbteDesde", "10008")]
    [InlineData("CbteHasta", "10010")]
    public async Task RequestRanges(string field, string code)
    {
        var xml = Sample("arca");
        Find(xml, field).Value = "0";
        Assert.Contains((await Post<Report>(xml)).Issues, i => i.Field == field && i.Code == code && i.Disposition == "blocker");
        Find(xml, field).Remove();
        Assert.Contains((await Post<Report>(xml)).Issues, i => i.Field == field && i.Code == null && i.Kind == Diagnosis.Missing && i.Disposition == "blocker");
    }

    [Fact]
    public async Task NoteRequiresAssociation()
    {
        var xml = Fixture("arca-nota");
        Assert.DoesNotContain((await Post<Report>(xml)).Issues, i => i.Disposition == "blocker");
        Find(xml, "CbtesAsoc").Remove();
        Assert.Contains((await Post<Report>(xml)).Issues, i => i.Code == "10197" && i.Disposition == "blocker");
    }

    [Fact]
    public async Task PartialAndUnknown()
    {
        foreach (var xml in new[] { "<Otro/>", "<FeCAEReq/>", "<FEXAuthorize/>" })
        {
            var report = await Post<Report>(XElement.Parse(xml));
            Assert.True(report.AnalysisIncomplete);
            Assert.DoesNotContain(report.Issues, i => i.Disposition == "blocker");
        }
    }

    [Fact]
    public async Task ExportResponseAndCorrectedRequest()
    {
        var response = XElement.Parse("<FEXAuthorizeResult><FEXResultAuth><Resultado>R</Resultado></FEXResultAuth></FEXAuthorizeResult>");
        Assert.Contains((await Post<Report>(response)).Issues, i => i.Disposition == "rejection");
        Assert.DoesNotContain((await Post<Report>(Fixture("arca-exportacion"))).Issues, i => i.Disposition is "rejection" or "blocker");
    }

    [Fact]
    public async Task ConditionalReceiverAndReference()
    {
        var xml = Sample("uy");
        Find(xml, "Receptor").Remove();
        Assert.Contains((await Post<Report>(xml)).Issues, i => i.Field == "Receptor" && i.Disposition == "blocker");
        Assert.Contains((await Post<Report>(Fixture("uy-referencia"))).Issues, i => i.Field == "NroCFERef" && i.Disposition == "blocker");
        Assert.DoesNotContain((await Post<Report>(Fixture("uy-global"))).Issues, i => i.Category == "Referencias" && i.Disposition == "blocker");
    }
}
