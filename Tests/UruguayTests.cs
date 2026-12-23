using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Xml;
using System.Xml.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
public class UruguayTests(WebApplicationFactory<Program> app) : IClassFixture<WebApplicationFactory<Program>>
{
    readonly HttpClient client = app.CreateClient();
    static string Sample(string name = "factura") => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../frontend/public/examples/uy-" + name + ".xml"));
    async Task<HttpResponseMessage> Send(string xml, string other = null)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(xml), "original", "test.xml");
        if (other != null) form.Add(new StringContent(other), "compared", "b.xml");
        return await client.PostAsync("/api/xml/" + (other == null ? "analyze" : "compare"), form);
    }
    async Task<Report> Analyze(string xml) => await (await Send(xml)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Report>();
    async Task<List<Row>> Compare(string x, string y) => (await (await Send(x, y)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Comparison>()).Fiscal;
    [Theory]
    [InlineData("rut", "RUCEmisor")]
    [InlineData("serie", "Serie")]
    [InlineData("receptor", "CodPaisRecep")]
    [InlineData("cae", "HNro")]
    [InlineData("vencido", "FecVenc")]
    [InlineData("rango", "Nro")]
    [InlineData("fecha", "FchEmis")]
    [InlineData("cambio", "TpoCambio")]
    [InlineData("iva", "MntIVATasaBasica")]
    [InlineData("producto", "MontoItem")]
    [InlineData("descuento", "DescuentoPct")]
    [InlineData("recargo", "RecargoPct")]
    [InlineData("total", "MntTotal")]
    [InlineData("cantidad", "CantCFE")]
    [InlineData("retencion", "MntTotRetenido")]
    [InlineData("referencia", "NroCFERef")]
    [InlineData("reporte", "NroHasta")]
    [InlineData("exportacion", "ClauVenta")]
    public async Task Finding(string name, string key)
    {
        var report = await Analyze(Sample(name));
        Assert.Contains(report.Issues, i => i.Field == key && i.Level == "Advertencia" && i.Path != null && i.Source != null && i.Category != "Bases");
    }
    [Theory]
    [InlineData("factura", "111")]
    [InlineData("ticket", "101")]
    [InlineData("minima", "111")]
    [InlineData("usd", "111")]
    [InlineData("credito", "112")]
    [InlineData("debito", "113")]
    [InlineData("parcial", "112")]
    [InlineData("global", "112")]
    [InlineData("exenta", "111")]
    [InlineData("boleta", "151")]
    [InlineData("contingencia", "211")]
    public async Task Local(string name, string type)
    {
        var report = await Analyze(Sample(name));
        Assert.Equal(type, Assert.Single(report.Dgi.Documents).Fields["TipoCFE"]);
        Assert.DoesNotContain(report.Issues, i => i.Category is not ("XSD" or "Firma") && i.Level != "Información");
    }
    [Fact]
    public async Task Catalog()
    {
        var all = await client.GetFromJsonAsync<CatalogItem[]>("/api/dgi/errors");
        Assert.Contains(all, x => x.Entry.Code == "E03" && x.Entry.Description.Contains("CAE"));
        Assert.DoesNotContain(all, x => x.Entry.Code == "E04" && x.Guide.Recommendation.Contains("CAE"));
        Assert.Equal(42, new DgiCatalog().Types.Count);
        var list = await client.GetFromJsonAsync<CatalogItem[]>("/api/dgi/errors?q=E04%20Firma");
        Assert.Equal(2, list.Length);
        Assert.Contains((await Analyze(Sample("desconocido"))).Issues, i => i.Code == "ZZ0" && i.Message.Contains("Ejemplo de rechazo") && i.Description == null);
    }
    [Fact]
    public async Task CaeBoundary()
    {
        var xml = Sample("rango");
        var issue = Assert.Single((await Analyze(xml)).Issues, i => i.Category == "CAE" && i.Field == "Nro");
        Assert.StartsWith("Formato CFE 25-2", issue.Source);
        Assert.Equal(("UY", "DGI", "CFE/eFact/Encabezado/IdDoc/Nro", "2150", "1000 a 2000", "warning", "blocker"),
            (issue.CountryCode, issue.Authority, issue.Path, issue.Value, issue.Expected, issue.Severity, issue.Disposition));
        Assert.DoesNotContain((await Analyze(xml.Replace(">2150<", ">2000<"))).Issues, i => i.Category == "CAE" && i.Field == "Nro");
    }

    [Fact]
    public async Task Context()
    {
        var ack = await Analyze(Sample("mixto-ack"));
        Assert.Contains(ack.Issues, i => i.Code == "AE" && i.Message.Contains("Recibido"));
        Assert.Contains(ack.Issues, i => i.Code == "E04" && i.Description.Contains("Firma") && !i.Recommendation.Contains("CAE"));
        Assert.Equal(2, (await Analyze("<Envelope><Body>" + Sample("sobre") + "</Body></Envelope>")).Dgi.Documents.Count);
        Assert.Null((await Analyze("<CFE xmlns='urn:otro'><TipoCFE>111</TipoCFE></CFE>")).Dgi);
        Assert.Null((await Analyze("<Otro><RUCEmisor>123</RUCEmisor></Otro>")).Dgi);
    }
    [Theory]
    [InlineData("parcial")]
    [InlineData("credito")]
    [InlineData("registrado")]
    [InlineData("recibido")]
    [InlineData("rechazado")]
    public async Task Link(string other)
    {
        foreach (var rows in new[] { await Compare(Sample(), Sample(other)), await Compare(Sample(other), Sample()) })
        {
            Assert.Contains(rows, r => r.Status == "Vinculado");
            if (other == "registrado") Assert.Contains(rows, r => r.Field.EndsWith("NomItem") && r.Status == "Diferente");
        }
    }
    [Theory]
    [InlineData("duplicado")]
    [InlineData("global")]
    [InlineData("referencia")]
    public async Task NoLink(string other) => Assert.DoesNotContain(await Compare(Sample(), Sample(other)), r => r.Status == "Vinculado");
    [Fact]
    public async Task Redaction()
    {
        var xml = Sample("xsd").Replace("<ns0:eFact", "<ns0:eFact token='SECRET'");
        Assert.Contains((await Analyze(xml)).Issues, i => i.Level == "Error" && i.Category == "XSD");
        Assert.DoesNotContain("SECRET", await (await Send("<CFE xmlns='http://cfe.dgi.gub.uy' xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance' xsi:schemaLocation='http://cfe.dgi.gub.uy file:///missing'><Password>SECRET</Password></CFE>")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("<!DOCTYPE CFE [<!ENTITY x SYSTEM 'file:///missing'>]><CFE>&x;</CFE>")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("<CFE>")).StatusCode);
    }
    [Fact]
    public async Task Foreign()
    {
        var report = await Analyze(Sample().Replace(">2</TipoDocRecep>", ">5</TipoDocRecep>").Replace("220000000016", "ABC").Replace(">UY<", ">BR<"));
        Assert.DoesNotContain(report.Issues, i => i.Category == "RUT");
        Assert.Equal(9, DgiValidator.Digit("210000000019"));
        Assert.Contains((await Analyze(Sample().Replace("210000000019", "210000000018"))).Issues, i => i.Expected == "Dígito 9");
    }
    [Fact]
    public async Task SignedReport()
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=Demo", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var xml = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        xml.LoadXml("""<ACKRepDiario xmlns="http://cfe.dgi.gub.uy" version="1.0"><Caratula><RUCReceptor>220000000016</RUCReceptor><RUCEmisor>210000000019</RUCEmisor><NomArch>demo.xml</NomArch><FecHRecibido>2026-04-01T00:00:00-03:00</FecHRecibido><IDEmisor>1</IDEmisor><IDReceptor>2</IDReceptor><Tmst>2026-04-01T00:00:00-03:00</Tmst></Caratula><Detalle><Estado>AR</Estado></Detalle></ACKRepDiario>""");
        var signer = new SignedXml(xml) { SigningKey = rsa };
        var reference = new Reference("");
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        signer.AddReference(reference);
        signer.KeyInfo.AddClause(new KeyInfoX509Data(cert));
        signer.ComputeSignature();
        xml.DocumentElement.AppendChild(xml.ImportNode(signer.GetXml(), true));
        var report = await Analyze(xml.OuterXml);
        Assert.Contains(report.Issues, i => i.Message.Contains("íntegra localmente"));
        Assert.Contains(report.Issues, i => i.Message.Contains("Compatible con XSD"));
        Assert.DoesNotContain("SignatureValue", report.Xml);
        Assert.Contains((await Analyze(xml.OuterXml.Replace("demo.xml", "otro.xml"))).Issues, i => i.Message.Contains("Firma no coincide"));
    }

    [Fact]
    public async Task SoapXmlData()
    {
        string Wrap(string xml) => "<Envelope><xmlData xmlns='http://dgi.gub.uy'><![CDATA[" + xml + "]]></xmlData></Envelope>";
        var report = await Analyze(Wrap(Sample("rechazado")));
        Assert.Contains(report.Issues, i => i.Code == "E04");
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Wrap("<!DOCTYPE CFE><CFE/>"))).StatusCode);
    }
    [Theory]
    [InlineData("122", "Información")]
    [InlineData("200", "Advertencia")]
    public async Task PrintedQr(string amount, string level)
    {
        var report = await Analyze(Sample().Replace("</eFact>", "<InfoAdicional>https://www.efactura.dgi.gub.uy/consultaQR/cfe?210000000019,111,A,1001," + amount + ",01/05/2026,TESTHASH</InfoAdicional></eFact>"));
        Assert.Contains(report.Issues, i => i.Category == "QR" && i.Level == level);
        Assert.DoesNotContain("TESTHASH", report.Xml);
    }
    [Fact]
    public async Task Retention()
    {
        var xml = Sample("retencion").Replace(">4</MntTotRetenido", ">5</MntTotRetenido").Replace(">122</MntPagar", ">127</MntPagar");
        Assert.DoesNotContain((await Analyze(xml)).Issues, i => i.Category is "Retenciones" or "Totales");
    }
    [Fact]
    public async Task SameNumberDifferentIssuer()
    {
        Assert.DoesNotContain(await Compare(Sample(), Sample().Replace("210000000019", "220000000016")), r => r.Status == "Vinculado");
    }
}
