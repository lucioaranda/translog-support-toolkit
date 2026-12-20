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
public class ChileTests(WebApplicationFactory<Program> app) : IClassFixture<WebApplicationFactory<Program>>
{
    readonly HttpClient client = app.CreateClient();
    static string Sample(string name = "factura") => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../frontend/public/examples/cl-" + name + ".xml"));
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
    [InlineData("6-K", true)]
    [InlineData("6-k", true)]
    [InlineData("11.111.111-1", true)]
    [InlineData("55555555-5", true)]
    [InlineData("11111111-2", false)]
    [InlineData("1.11.111-1", false)]
    [InlineData("111111111", false)]
    [InlineData("0-0", false)]
    [InlineData("", false)]
    public void Rut(string value, bool valid) => Assert.Equal(valid, SiiXml.ValidRut(value));
    [Theory]
    [InlineData("RSC", "RSC")]
    [InlineData("Firma", "RFR")]
    [InlineData("Caratula", "RCT")]
    [InlineData("EstadoRecepEnv", "90")]
    [InlineData("Intercambio", "99")]
    [InlineData("TRACKID", "7")]
    [InlineData("QueryEstDte", "DNK")]
    public async Task Catalog(string q, string code)
    {
        var result = await client.GetFromJsonAsync<CatalogItem[]>("/api/sii/errors?q=" + q);
        Assert.Contains(result, i => i.Entry.Code == code && i.Source.Contains("sii.cl/"));
    }
    [Fact]
    public async Task Origins()
    {
        var rows = await client.GetFromJsonAsync<CatalogItem[]>("/api/sii/errors");
        Assert.Equal(95, rows.Length); Assert.Equal(59, rows.Select(r => r.Entry.Code).Distinct().Count());
        Assert.Equal(rows.Length, rows.Select(r => (r.Entry.Code, r.Entry.Scope)).Distinct().Count());
        Assert.Contains(rows, i => i.Entry.Code == "0" && i.Entry.Scope == "Resultado comercial DTE");
        Assert.Empty(await client.GetFromJsonAsync<CatalogItem[]>("/api/sii/errors?q=XYZ998"));
    }
    [Theory]
    [InlineData("rut", "RUTEmisor")]
    [InlineData("iva", "IVA")]
    [InlineData("total", "MntTotal")]
    [InlineData("folio", "Folio")]
    [InlineData("caf", "TD")]
    [InlineData("ted", "MNT")]
    [InlineData("firma", "Signature")]
    [InlineData("xsd", "Folio")]
    [InlineData("moneda", "TpoMoneda")]
    [InlineData("referencia", "FolioRef")]
    [InlineData("errores", "FchEmis")]
    public async Task Diagnostic(string file, string field)
    {
        var r = await Analyze(Sample(file)); Assert.Contains(r.Issues, i => i.Field == field && i.Level == "Error" && i.Category != "XSD");
    }
    [Theory]
    [InlineData("factura", "33", "11900")]
    [InlineData("descuento", "33", "10710")]
    [InlineData("recargo", "33", "13090")]
    [InlineData("exenta", "34", "10000")]
    [InlineData("adicional", "33", "15050")]
    [InlineData("compra", "46", "10000")]
    [InlineData("exportacion", "110", "10000")]
    [InlineData("guia", "52", "0")]
    [InlineData("boleta", "39", "11900")]
    [InlineData("boleta-exenta", "41", "10000")]
    [InlineData("texto", "61", "0")]
    [InlineData("debito", "56", "11900")]
    [InlineData("anula", "61", "11900")]
    [InlineData("parcial", "61", "5950")]
    [InlineData("nc-exportacion", "112", "10000")]
    [InlineData("nd-exportacion", "111", "10000")]
    public async Task Amounts(string file, string type, string amount)
    {
        var r = await Analyze(Sample(file)); var doc = Assert.Single(r.Sii.Documents);
        Assert.Equal(type, doc.Type); Assert.Equal(amount, doc.Data["MntTotal"]);
        Assert.DoesNotContain(r.Issues, i => i.Category == "Importes" || i.Category == "IVA");
        if (type != "52") Assert.Contains(doc.Checks, c => c.StartsWith("MntTotal ="));
    }
    [Theory]
    [InlineData("factura", "<IVA>1900</IVA>", "", "MntTotal")]
    [InlineData("factura", "<QtyItem>1</QtyItem>", "", "MontoItem")]
    [InlineData("factura", "<MntNeto>10000</MntNeto>", "<MntNeto>ABC</MntNeto>", "MntTotal")]
    public async Task Missing(string name, string find, string change, string field)
    {
        var r = await Analyze(Sample(name).Replace(find, change));
        Assert.Contains(r.Sii.Documents[0].Skipped, s => s.StartsWith(field));
        Assert.DoesNotContain(r.Issues, i => i.Category == "Importes" && i.Field == field && i.Expected != "");
    }
    [Theory]
    [InlineData("factura", "QtyItem", "2", "MontoItem")]
    [InlineData("factura", "NroLinDet", "9", "NroLinDet")]
    [InlineData("factura", "TasaIVA", "15", "TasaIVA")]
    [InlineData("factura", "Folio", "10000000000", "Folio")]
    [InlineData("factura", "RznSoc", "", "RznSoc")]
    [InlineData("compra", "MontoImp", "1500", "MontoImp")]
    [InlineData("guia", "IndTraslado", "11", "IndTraslado")]
    [InlineData("parcial", "CodRef", "4", "CodRef")]
    [InlineData("exportacion", "TpoCambio", "0", "TpoCambio")]
    [InlineData("exportacion", "MntTotOtrMnda", "10", "MntTotOtrMnda")]
    [InlineData("ted", "FE", "2024-12-11", "FE")]
    [InlineData("ted", "FA", "2025-03-01", "FA")]
    [InlineData("ted", "IT1", "Otro", "IT1")]
    [InlineData("ted", "F", "2", "F")]
    [InlineData("ted", "RE", "22222222-2", "RE")]
    [InlineData("ted", "H", "0", "RNG")]
    [InlineData("multiple", "NroDTE", "1", "NroDTE")]
    [InlineData("multiple", "RutEmisor", "22222222-2", "RutEmisor")]
    public async Task Change(string name, string key, string value, string field)
    {
        var x = XElement.Parse(Sample(name)); x.Nodes(key).First().Value = value;
        var r = await Analyze(x.ToString()); Assert.Contains(r.Issues, i => i.Field == field && i.Category != "XSD");
    }
    [Fact]
    public async Task History()
    {
        var r = await Analyze(Sample().Replace("2025-01-01", "2002-01-01").Replace(">19<", ">18<"));
        Assert.DoesNotContain(r.Issues, i => i.Field == "TasaIVA");
    }
    [Fact]
    public async Task Mixed()
    {
        var x = XElement.Parse(Sample()); var t = x.Nodes("Totales").First(); t.Add(new XElement(t.Name.Namespace + "MntExe", 10000)); x.Nodes("MntTotal").First().Value = "21900";
        var line = new XElement(x.Nodes("Detalle").First()); line.Add(new XElement(t.Name.Namespace + "IndExe", 1)); line.Nodes("NroLinDet").First().Value = "2"; x.Nodes("Documento").First().Add(line);
        var d = (await Analyze(x.ToString())).Sii.Documents[0]; Assert.Contains(d.Checks, s => s.StartsWith("MntExe =")); Assert.Contains(d.Checks, s => s.StartsWith("MntTotal ="));
    }
    [Fact]
    public async Task Special()
    {
        var r = await Analyze(Sample("adicional").Replace("<TipoImp>24</TipoImp>", "<TipoImp>28</TipoImp><TIEBase>10</TIEBase><TIEVariable>-1</TIEVariable>"));
        Assert.Contains(r.Issues, i => i.Field == "MontoImp" && i.Expected == "9" && i.Level == "Advertencia");
    }
    [Fact]
    public async Task Multiple()
    {
        var r = await Analyze(Sample("multiple")); Assert.Equal(new[] { "11900", "5950" }, r.Sii.Documents.Select(d => d.Data["MntTotal"]));
        var dup = await Analyze(Sample("multiple").Replace("<Folio>2", "<Folio>1").Replace("D33F2", "D33F1"));
        Assert.Contains(dup.Issues, i => i.Message.Contains("duplicado en el archivo")); Assert.Contains(dup.Issues, i => i.Message.Contains("Identificadores XML"));
    }
    [Fact]
    public async Task Responses()
    {
        var r = await Analyze(Sample("resultados")); Assert.Contains(r.Issues, i => i.Message.Contains("XSD conforme"));
        Assert.Equal("1", r.Sii.Results[1]["RECHAZO"]); Assert.Equal("123", r.Sii.Results[2]["TRACKID"]);
        Assert.Contains((await Analyze(Sample("desconocido"))).Issues, i => i.Code == "DEMO" && i.Message == "Mensaje de prueba" && i.Description == null);
        Assert.Contains((await Analyze(Sample("rechazo"))).Issues, i => i.Code == "RSC" && i.Level == "Error");
    }
    [Theory]
    [InlineData("<RECEPCIONDTE><STATUS>0</STATUS><TRACKID>11</TRACKID></RECEPCIONDTE>", "Recepción técnica", "Información")]
    [InlineData("<RespuestaDTE><ResultadoDTE><EstadoDTE>1</EstadoDTE></ResultadoDTE></RespuestaDTE>", "Resultado comercial DTE", "Observación")]
    [InlineData("<RespuestaDTE><RecepcionDTE><EstadoRecepDTE>1</EstadoRecepDTE></RecepcionDTE></RespuestaDTE>", "Recepción DTE", "Error")]
    [InlineData("<Envelope><getEstUpReturn>&lt;RESPUESTA&gt;&lt;RESP_HDR&gt;&lt;ESTADO&gt;EPR&lt;/ESTADO&gt;&lt;/RESP_HDR&gt;&lt;/RESPUESTA&gt;</getEstUpReturn></Envelope>", "QueryEstUp", "Información")]
    [InlineData("<RESP_HDR><ESTADO>DOK</ESTADO><GLOSA_ESTADO>OK</GLOSA_ESTADO></RESP_HDR>", "QueryEstDte", "Información")]
    public async Task Service(string xml, string scope, string level) => Assert.Contains((await Analyze(xml)).Issues, i => i.Category == scope && i.Level == level && i.Description != null);
    [Theory]
    [InlineData("factura", "parcial", "Esperable")]
    [InlineData("texto", "factura", "Vinculado")]
    [InlineData("factura", "registrado", "Diferente")]
    [InlineData("factura", "referencia", "Revisión manual")]
    [InlineData("multiple", "resultados", "Vinculado")]
    [InlineData("rechazo", "factura", "Revisión manual")]
    [InlineData("exportacion", "nc-exportacion", "Vinculado")]
    public async Task Pairs(string a, string b, string status) => Assert.Contains(await Compare(Sample(a), Sample(b)), row => row.Status == status);
    [Fact]
    public async Task Ambiguous()
    {
        var twice = Sample("multiple").Replace("<Folio>2", "<Folio>1");
        Assert.DoesNotContain(await Compare(twice, Sample()), r => r.Status == "Vinculado");
    }
    [Theory]
    [InlineData("RespuestaDTE")]
    [InlineData("EnvioRecibos")]
    [InlineData("Recibo")]
    [InlineData("EnvioBOLETA")]
    [InlineData("EnvioDTE")]
    [InlineData("DTE")]
    public async Task Schema(string tag)
    {
        var r = await Analyze($"<{tag} xmlns='http://www.sii.cl/SiiDte' xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance' xsi:schemaLocation='http://www.sii.cl/SiiDte https://example.invalid/schema'><DocumentoRecibo/></{tag}>");
        Assert.Contains(r.Issues, i => i.Category == "XSD" && i.Level == "Error");
    }
    [Fact]
    public async Task Secret()
    {
        var r = await Send("<Envelope><Password>HIDDEN</Password><RSASK>HIDDEN</RSASK>" + Sample().Replace("Demo</RznSoc>", "<RSASK>HIDDEN</RSASK></RznSoc>") + "</Envelope>");
        Assert.DoesNotContain("HIDDEN", await r.EnsureSuccessStatusCode().Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("<getEstUpReturn>&lt;!DOCTYPE X&gt;&lt;X/&gt;</getEstUpReturn>")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send("<r>" + string.Concat(Enumerable.Repeat("<DTE/>", 101)) + "</r>")).StatusCode);
    }
    [Fact]
    public async Task Ted()
    {
        using var rsa = RSA.Create(2048); var pk = rsa.ExportParameters(false);
        var raw = Sample("ted").Replace("<MNT>1<", "<MNT>11900<").Replace("Producto Demo", "A &amp; B").Replace("AQ==", Convert.ToBase64String(pk.Modulus)).Replace("Aw==", Convert.ToBase64String(pk.Exponent));
        var dd = Regex.Match(raw, "<DD>.*?</DD>", RegexOptions.Singleline).Value;
        var signed = rsa.SignData(Encoding.Latin1.GetBytes(Regex.Replace(dd, @">\s+<", "><")), HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1);
        raw = raw.Replace("AA==</FRMT>", Convert.ToBase64String(signed) + "</FRMT>");
        Assert.Contains((await Analyze(raw)).Issues, i => i.Message.Contains("Integridad TED verificada"));
        Assert.Contains((await Analyze(raw.Replace("A &amp; B", "A + B"))).Issues, i => i.Message.Contains("Firma TED no coincide"));
    }
    [Fact]
    public async Task Signature()
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=Demo", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var xml = new XmlDocument { PreserveWhitespace = true }; xml.LoadXml(Sample());
        var signer = new SignedXml(xml) { SigningKey = rsa }; signer.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA1Url;
        signer.AddReference(new Reference("#D33F1") { DigestMethod = SignedXml.XmlDsigSHA1Url });
        signer.KeyInfo.AddClause(new KeyInfoX509Data(cert)); signer.ComputeSignature();
        xml.DocumentElement.AppendChild(xml.ImportNode(signer.GetXml(), true));
        var raw = xml.OuterXml;
        Assert.Contains((await Analyze(raw)).Issues, i => i.Message.Contains("Integridad XMLDSig verificada"));
        foreach (var bad in new[] { raw.Replace("11900", "8888"), raw.Replace("#D33F1", "https://example.invalid"), raw.Replace("</DTE>", "<Documento ID='other'/></DTE>"), raw.Replace("</DTE>", "<Otro ID='D33F1'/></DTE>") })
        {
            var r = await Analyze(bad); Assert.Contains(r.Issues, i => i.Category == "Firma" && i.Level == "Error"); Assert.DoesNotContain(r.Issues, i => i.Message.Contains("Integridad XMLDSig verificada"));
        }
    }
    [Fact]
    public async Task PartialRetention()
    {
        var xml = Sample("compra").Replace(">15<", ">30<").Replace("<TasaImp>19", "<TasaImp>10").Replace("<MontoImp>1900", "<MontoImp>1000").Replace("<MntTotal>10000", "<IVANoRet>900</IVANoRet><MntTotal>10900");
        var d = (await Analyze(xml)).Sii.Documents[0];
        Assert.Contains(d.Checks, c => c.StartsWith("IVANoRet =")); Assert.Contains(d.Checks, c => c.StartsWith("MntTotal ="));
        Assert.Contains((await Analyze(xml.Replace(">900<", ">950<"))).Issues, i => i.Field == "IVANoRet");
    }
    [Fact]
    public async Task Ticket()
    {
        var xml = Sample("boleta").Replace("22222222-2</RUTRecep>", "0</RUTRecep><CdgIntRecep>ABC</CdgIntRecep>");
        Assert.DoesNotContain((await Analyze(xml)).Issues, i => i.Category == "RUT");
        Assert.Contains((await Analyze(Sample("boleta-exenta").Replace("</IdDoc>", "<IndMntNeto>2</IndMntNeto></IdDoc>"))).Issues, i => i.Field == "IndMntNeto");
    }
    [Fact]
    public async Task Global()
    {
        var xml = Sample().Replace("</Documento>", "<DscRcgGlobal><NroLinDR>1</NroLinDR><TpoMov>D</TpoMov><TpoValor>%</TpoValor><ValorDR>10</ValorDR></DscRcgGlobal></Documento>");
        Assert.Contains((await Analyze(xml)).Issues, i => i.Field == "MntNeto" && i.Expected == "9000");
    }
    [Fact]
    public async Task Gross()
    {
        var xml = Sample("boleta").Replace("<IndMntNeto>2</IndMntNeto>", "").Replace("<MontoItem>10000", "<MontoItem>11900").Replace("<PrcItem>10000", "<PrcItem>11900");
        Assert.Contains((await Analyze(xml)).Sii.Documents[0].Checks, c => c.Contains("brutas"));
    }
    [Fact]
    public async Task Payment()
    {
        var xml = Sample().Replace("</IdDoc>", "<FmaPago>9</FmaPago><MntCancel>1000</MntCancel><SaldoInsol>100</SaldoInsol><FchVenc>2024-01-01</FchVenc></IdDoc>");
        var r = await Analyze(xml);
        foreach (var k in new[] { "FmaPago", "FchVenc", "SaldoInsol" }) Assert.Contains(r.Issues, i => i.Field == k && i.Category != "XSD");
    }
    [Fact]
    public async Task Customs()
    {
        var xml = Sample("exportacion").Replace("<Totales>", "<Transporte><Aduana><PesoBruto>5</PesoBruto><CodUnidPesoBruto>1</CodUnidPesoBruto><PesoNeto>6</PesoNeto><CodUnidPesoNeto>1</CodUnidPesoNeto><TotBultos>2</TotBultos><TipoBultos><CantBultos>3</CantBultos></TipoBultos><MntFlete>-1</MntFlete></Aduana></Transporte><Totales>");
        var r = await Analyze(xml);
        foreach (var k in new[] { "PesoNeto", "TotBultos", "MntFlete" }) Assert.Contains(r.Issues, i => i.Field == k && i.Category != "XSD");
    }
    [Fact]
    public async Task Reference()
    {
        var xml = Sample("parcial").Replace("<TpoDocRef>33", "<TpoDocRef>801").Replace("<FolioRef>1", "<FolioRef>OC-X");
        Assert.DoesNotContain((await Analyze(xml)).Issues, i => i.Field == "FolioRef");
        var r = await Analyze(Sample("parcial").Replace("<Referencia>", "<Otra>").Replace("</Referencia>", "</Otra>"));
        Assert.Contains(r.Issues, i => i.Field == "Referencia");
    }
    [Fact]
    public async Task Rounding()
    {
        var r = await Analyze(Sample().Replace("11900", "11899"));
        Assert.Contains(r.Issues, i => i.Level == "Advertencia" && i.Message.Contains("redondeo"));
    }
}
