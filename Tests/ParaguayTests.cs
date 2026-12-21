using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Json;
using System.Net;
using System.Xml.Linq;
using System.Xml;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Security.Cryptography.X509Certificates;
using System.Text;

public class ParaguayTests(WebApplicationFactory<Program> app) : IClassFixture<WebApplicationFactory<Program>>
{
    readonly HttpClient client = app.CreateClient();
    static readonly SifenCatalog catalog = new();
    static string Example(string name = "factura") => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../frontend/public/examples/py-" + name + ".xml"));
    static string Edit(string xml, params (string key, string value)[] changes)
    {
        var x = XElement.Parse(xml);
        foreach (var (k, v) in changes)
        {
            var node = x.Nodes(k).First();
            if (v == null) node.Remove(); else node.Value = v;
        }
        return x.ToString();
    }
    async Task<HttpResponseMessage> Send(string xml, string other = null)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(xml), "original", "demo.xml");
        if (other != null) form.Add(new StringContent(other), "compared", "second.xml");
        return await client.PostAsync("/api/xml/" + (other == null ? "analyze" : "compare"), form);
    }
    async Task<Report> Analyze(string xml) => await (await Send(xml)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Report>();
    async Task<Comparison> Compare(string a, string b) => await (await Send(a, b)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Comparison>();
    [Theory]
    [InlineData("2441", "2441")]
    [InlineData("documentos asociados", "2441")]
    [InlineData("dNumIDRec", "2441")]
    [InlineData("CDC asociado no corresponde al receptor", "2441")]
    [InlineData("siRecepLoteDE", "0300")]
    [InlineData("código QR", "2500")]
    [InlineData("dBasExe", "1921")]
    public async Task Search(string query, string code)
    {
        var data = await client.GetFromJsonAsync<CatalogItem[]>("/api/sifen/errors?q=" + Uri.EscapeDataString(query));
        Assert.Contains(data, e => e.Entry.Code == code && e.Source.Contains("dnit.gov.py") && e.Entry.Page > 0);
    }
    [Fact]
    public void Registry()
    {
        var data = catalog.Search(null).ToArray();
        Assert.Equal(570, data.Length); Assert.Equal(509, data.Select(e => e.Entry.Code).Distinct().Count());
        Assert.All(data, e => Assert.True(e.Entry.Description.Length > 0 && e.Source.Contains("#page=")));
        Assert.Null(catalog.Lookup("1322")); Assert.All(catalog.Search("1322"), i => Assert.Contains("Histórico", i.Entry.Scope)); Assert.Null(catalog.Lookup("0421")); Assert.Null(catalog.Lookup("2419")); Assert.Empty(catalog.Search("9999"));
        Assert.Equal(2, catalog.Search("2416").Count()); Assert.Contains("NT 10", catalog.Lookup("2441").Source);
    }
    [Fact]
    public async Task MixedLot()
    {
        var py = (await Analyze(Example("lote"))).Sifen;
        Assert.Equal(3, py.Results.Count);
        Assert.Equal("Lote", py.Results[0].Scope); Assert.Empty(py.Results[0].Cdc);
        Assert.Equal("Aprobado", py.Results[1].State); Assert.Equal("0000000000", py.Results[1].Protocol);
        Assert.NotEqual(py.Results[1].Cdc, py.Results[2].Cdc); Assert.Equal("Rechazado", py.Results[2].Outcome);
    }
    [Theory]
    [InlineData("0300", "recibido")]
    [InlineData("0361", "procesamiento")]
    [InlineData("0362", "concluido")]
    [InlineData("0600", "registrado")]
    [InlineData("0421", "Sin estado")]
    [InlineData("0422", "encontrado")]
    public async Task States(string code, string expected)
    {
        var report = await Analyze($"<r><dCodRes>{code}</dCodRes></r>");
        Assert.Contains(expected, Assert.Single(report.Sifen.Results).Outcome);
    }
    [Fact]
    public async Task Unknown()
    {
        var r = await Analyze(Example("desconocido")); var i = Assert.Single(r.Issues, x => x.Code == "9999");
        Assert.Contains("sin catalogar", i.Message); Assert.Contains("desconocido", i.Description);
    }
    [Theory]
    [InlineData("factura")]
    [InlineData("credito")]
    [InlineData("parcial")]
    [InlineData("debito")]
    [InlineData("usd")]
    [InlineData("registrado")]
    public async Task ValidUnsigned(string name)
    {
        var r = await Analyze(Example(name));
        var doc = Assert.Single(r.Sifen.Documents);
        Assert.Equal(11, doc.Parts.Count); Assert.All(doc.Parts, p => Assert.Equal(p.Expected, p.Actual));
        Assert.Contains("Signature", Assert.Single(r.Issues, x => x.Level == "Error").Expected);
        Assert.Contains(doc.Skipped, x => x.Contains("Firma ausente"));
        Assert.True(SifenValidator.ValidId(doc.Cdc));
    }
    [Fact]
    public void OfficialId()
    {
        Assert.True(SifenValidator.ValidId("01444444017001001001452822017012515873260988"));
        Assert.False(SifenValidator.ValidId("01444444017001001001452822017012515873260989"));
    }
    [Theory]
    [InlineData("cdc", "1003")]
    [InlineData("ruc", "1253")]
    [InlineData("timbrado", "1103")]
    [InlineData("iva", "1911")]
    [InlineData("iva", "1913")]
    [InlineData("totales", "2362")]
    [InlineData("multiple", "1000")]
    public async Task Samples(string name, string code)
    {
        var r = await Analyze(Example(name)); Assert.Contains(r.Issues, i => i.Code == code && i.Source != null && i.Cdc != null);
    }
    [Theory]
    [InlineData("dNumTim", null)]
    [InlineData("dNumTim", "00000000")]
    [InlineData("dNumDoc", "0000000")]
    [InlineData("dEst", "01")]
    [InlineData("dPunExp", "XX1")]
    [InlineData("dCodSeg", "000000001")]
    [InlineData("dRucEm", "x")]
    [InlineData("dRucRec", null)]
    [InlineData("dRucRec", "01")]
    [InlineData("dDVRec", "9")]
    [InlineData("iTipCont", "3")]
    [InlineData("iNatRec", "7")]
    [InlineData("iTiOpe", "0")]
    [InlineData("cPaisRec", "ZZZ")]
    [InlineData("dNomRec", null)]
    [InlineData("dNomEmi", null)]
    [InlineData("cActEco", "*")]
    [InlineData("dFeEmiDE", "2026-02-29T09:00:00")]
    [InlineData("dFecFirma", "ayer")]
    [InlineData("dFeIniT", "2025-14-01")]
    [InlineData("iTipEmi", "5")]
    [InlineData("iTiDE", "4")]
    [InlineData("dDesTiDE", "Texto")]
    [InlineData("dNumDoc", "0000002")]
    [InlineData("dFeEmiDE", "2026-01-02T11:11:11")]
    [InlineData("dRucEm", "99999992")]
    [InlineData("cMoneOpe", "XXXZ")]
    [InlineData("cMoneOpe", "")]
    [InlineData("cUniMed", "x")]
    [InlineData("dCantProSer", "-1")]
    [InlineData("dPUniProSer", "1,00")]
    [InlineData("dTotBruOpeItem", "222")]
    [InlineData("dTotOpeItem", "219")]
    [InlineData("dDescItem", "5", "dTotOpeItem")]
    [InlineData("dAntPreUniIt", "1", "dTotAntItem")]
    [InlineData("dAntGloPreUniIt", "1", "dTotAnt")]
    [InlineData("dDescGloItem", "1", "dTotDescGlotem")]
    [InlineData("dSub10", "221")]
    [InlineData("dSub5", "1")]
    [InlineData("dSubExo", "1")]
    [InlineData("dSubExe", "1")]
    [InlineData("dPropIVA", "75")]
    [InlineData("dTasaIVA", "20")]
    [InlineData("iAfecIVA", "6")]
    [InlineData("dDesAfecIVA", "Exento")]
    [InlineData("dBasExe", "11")]
    [InlineData("dLiqIVAItem", "21")]
    [InlineData("dTotIVA", "22")]
    [InlineData("dBaseGrav10", "250")]
    [InlineData("dTBasGraIVA", "250")]
    [InlineData("dIVA10", "22")]
    [InlineData("dRedon", "1", "dTotGralOpe")]
    [InlineData("dLiqTotIVA10", "1", "dTotIVA")]
    [InlineData("dTotGralOpe", "-3")]
    [InlineData("dTotDesc", "1")]
    [InlineData("dDescTotal", "1")]
    [InlineData("dAnticipo", "1")]
    [InlineData("iCondOpe", "3")]
    [InlineData("iTiPago", "88")]
    [InlineData("dMonTiPag", "-10")]
    [InlineData("cMoneTiPag", "XYZ")]
    [InlineData("gPaConEIni", null)]
    public async Task InvalidField(string key, string value, string target = null)
    {
        var r = await Analyze(Edit(Example(), (key, value)));
        Assert.Contains(r.Issues, i => i.Category != "XSD" && i.Field == (target ?? key) && i.Path != null);
    }
    [Theory]
    [InlineData("12")]
    [InlineData("x1999999915001001000000122026010114567890017")]
    public async Task InvalidId(string id)
    {
        var x = XElement.Parse(Example()); x.Nodes("DE").Single().SetAttributeValue("Id", id);
        Assert.Contains((await Analyze(x.ToString())).Issues, i => i.Field == "DE/@Id");
    }
    [Fact]
    public async Task Version()
    {
        var r = await Analyze(Edit(Example("iva"), ("dVerFor", "999")));
        Assert.Empty(r.Sifen.Documents.Single().Parts); Assert.DoesNotContain(r.Issues, i => i.Code == "1911");
    }
    [Theory]
    [InlineData("2", "0", "0", "0", "0", "0", "220", "Exonerado (Art. 100 - Ley 6380/2019)")]
    [InlineData("3", "0", "0", "0", "0", "0", "220", "Exento")]
    [InlineData("1", "5", "100", "200", "10", "0", "210", "Gravado IVA")]
    [InlineData("4", "10", "50", "100", "10", "100", "210", "Gravado parcial (Grav- Exento)")]
    public async Task Tax(string mode, string rate, string prop, string basis, string iva, string exempt, string net, string description)
    {
        var xml = Edit(Example(), ("iAfecIVA", mode), ("dDesAfecIVA", description), ("dPropIVA", prop), ("dTasaIVA", rate), ("dBasGravIVA", basis), ("dLiqIVAItem", iva), ("dBasExe", exempt), ("dTotOpeItem", net));
        Assert.DoesNotContain((await Analyze(xml)).Issues, i => i.Category == "IVA");
        Assert.Contains((await Analyze(Edit(xml, ("dLiqIVAItem", "11")))).Issues, i => i.Category == "IVA" && i.Item == 1);
    }
    [Fact]
    public async Task MissingOperands()
    {
        var r = await Analyze(Edit(Example(), ("dAntPreUniIt", null), ("dSubExe", null)));
        Assert.DoesNotContain(r.Issues, i => i.Code is "1853" or "2362");
        Assert.Contains(r.Sifen.Documents.Single().Skipped, x => x.Contains("dTotOpeItem"));
    }
    [Theory]
    [InlineData("dTiCam", "0", "dTiCam")]
    [InlineData("dTotalGs", "12", "dTotalGs")]
    [InlineData("dCondTiCam", "2", "dTiCamIt")]
    public async Task Exchange(string key, string val, string target) => Assert.Contains((await Analyze(Edit(Example("usd"), (key, val)))).Issues, i => i.Field == target);
    [Theory]
    [InlineData("dTotGralOpe", "220.5", false)]
    [InlineData("dTotGralOpe", "220.51", true)]
    [InlineData("dTotGralOpe", "219.5", false)]
    [InlineData("dTotGralOpe", "219.49", true)]
    public async Task Rounding(string field, string value, bool discrepancy)
    {
        var r = await Analyze(Edit(Example(), (field, value)));
        Assert.Equal(discrepancy, r.Issues.Any(x => x.Code == "2365"));
    }
    [Theory]
    [InlineData("iTipTra", null, "1202")]
    [InlineData("iTImp", null, "1204")]
    [InlineData("dDesTImp", "Otro", "1205")]
    [InlineData("dCondTiCam", "1", "1208")]
    [InlineData("dTiCam", "8000", "1210")]
    [InlineData("dTiCamIt", "8000", "1856")]
    [InlineData("iTiContRec", null, "1302")]
    [InlineData("gOpeCom", null, "1200")]
    [InlineData("gTotSub", null, "2350")]
    [InlineData("gValorItem", null, "1850")]
    [InlineData("iCondOpe", "2", "1700")]
    public async Task GroupRules(string field, string v, string code)
    {
        var xml = Example();
        if (field is "dCondTiCam" or "dTiCam" or "dTiCamIt") xml = xml.Replace("</gOpeCom>", $"<{field}>{v}</{field}></gOpeCom>").Replace("</gValorItem>", $"<{field}>{v}</{field}></gValorItem>");
        else xml = Edit(xml, (field, v));
        Assert.Contains((await Analyze(xml)).Issues, x => x.Code == code);
    }
    [Fact]
    public async Task Installments()
    {
        var x = Edit(Example(), ("iCondOpe", "2"), ("dMonTiPag", "10"), ("dDCondOpe", "Crédito")).Replace("</gCamCond>", "<gPagCred><iCondCred>2</iCondCred><dDCondCred>Cuota</dDCondCred><dCuotas>1</dCuotas><dMonEnt>10</dMonEnt><gCuotas><cMoneCuo>PYG</cMoneCuo><dDMoneCuo>Guarani</dDMoneCuo><dMonCuota>210</dMonCuota><dVencCuo>2026-03-01</dVencCuo></gCuotas></gPagCred></gCamCond>");
        Assert.DoesNotContain((await Analyze(x)).Issues, i => i.Field is "dCuotas" or "dMonCuota" or "dVencCuo");
        var r = await Analyze(Edit(x, ("dVencCuo", "2025-01-01"), ("dCuotas", "2"), ("dMonCuota", "1")));
        foreach (var k in new[] { "dCuotas", "dMonCuota", "dVencCuo" }) Assert.Contains(r.Issues, i => i.Field == k);
    }
    [Fact]
    public async Task Person()
    {
        var x = Edit(Example(), ("iNatRec", "2"), ("iTiOpe", "4"), ("cPaisRec", "ARG"), ("dRucRec", null), ("dDVRec", null), ("iTiContRec", null));
        Assert.DoesNotContain((await Analyze(x)).Issues, i => i.Category == "Receptor");
        x = Edit(x, ("iTiOpe", "2"));
        Assert.Contains((await Analyze(x)).Issues, i => i.Code == "1320");
        x = Edit(x, ("cPaisRec", "PRY"));
        Assert.Contains((await Analyze(x)).Issues, i => i.Code == "1314");
        x = Edit(x, ("dNomRec", "Sin Nombre")).Replace("</gDatRec>", "<iTipIDRec>5</iTipIDRec><dDTipIDRec>Innominado</dDTipIDRec><dNumIDRec>0</dNumIDRec></gDatRec>");
        Assert.DoesNotContain((await Analyze(x)).Issues, i => i.Category == "Receptor");
        Assert.Contains((await Analyze(Edit(x, ("dTotGralOpe", "7000000")))).Issues, i => i.Code == "1321");
        Assert.DoesNotContain((await Analyze(Edit(x, ("dTotGralOpe", "7000000"), ("iTipTra", "13")))).Issues, i => i.Code == "1321");
        Assert.Contains((await Analyze(Example().Replace("</gDatRec>", "<iTipIDRec>2</iTipIDRec></gDatRec>"))).Issues, i => i.Code == "1311");
    }
    [Theory]
    [InlineData("iMotEmi", "0", "iMotEmi")]
    [InlineData("gCamDEAsoc", null, "gCamDEAsoc")]
    [InlineData("dCdCDERef", "123", "dCdCDERef")]
    [InlineData("iTipDocAso", "3", "iTipDocAso")]
    [InlineData("dDesMotEmi", "Otro", "dDesMotEmi")]
    public async Task Notes(string k, string value, string field) => Assert.Contains((await Analyze(Edit(Example("credito"), (k, value)))).Issues, i => i.Field == field);
    [Fact]
    public async Task Printed()
    {
        var x = Edit(Example("credito"), ("iTipDocAso", "2"), ("dCdCDERef", null));
        Assert.Contains((await Analyze(x)).Issues, i => i.Code == "2405");
        x = x.Replace("</gCamDEAsoc>", "<dNTimDI>12345678</dNTimDI><dEstDocAso>001</dEstDocAso><dPExpDocAso>001</dPExpDocAso><dNumDocAso>0000001</dNumDocAso><iTipoDocAso>1</iTipoDocAso><dFecEmiDI>2025-01-01</dFecEmiDI></gCamDEAsoc>");
        Assert.DoesNotContain((await Analyze(x)).Issues, i => i.Category == "Documentos asociados");
    }
    [Theory]
    [InlineData("credito")]
    [InlineData("parcial")]
    [InlineData("debito")]
    [InlineData("receptor")]
    public async Task Pair(string name)
    {
        foreach (bool reverse in new[] { false, true })
        {
            var r = await Compare(Example(reverse ? name : "factura"), Example(reverse ? "factura" : name));
            Assert.Contains(r.Fiscal, x => x.Field.EndsWith("CDC asociado") && x.Status == "Igual");
            if (name == "parcial") Assert.Contains(r.Fiscal, x => x.Field.EndsWith("dTotGralOpe") && x.Status == "Esperable");
            if (name == "receptor") Assert.Contains(r.Fiscal, x => x.Description.StartsWith("2441"));
            else Assert.DoesNotContain(r.Fiscal, x => x.Description.StartsWith("2441"));
        }
    }
    [Fact]
    public async Task Comparisons()
    {
        var r = await Compare(Example(), Example("registrado"));
        Assert.Contains(r.Rows, x => x.Field.Contains("dProtAut")); Assert.DoesNotContain(r.Fiscal, x => x.Field.Contains("dProtAut"));
        Assert.Contains(r.Fiscal, x => x.Field.EndsWith("dDesProSer") && x.Status == "Diferente");
        r = await Compare(Example("credito"), Example("rechazo"));
        Assert.Contains(r.Fiscal, x => x.Status == "Vinculado" && x.Original.Contains("dRucRec=") && x.Description.Contains("NT 10"));
        r = await Compare(Example(), Example("rechazo")); Assert.All(r.Fiscal, x => Assert.Equal("Revisar", x.Status));
        r = await Compare(Example(), Example("referencia")); Assert.Contains(r.Fiscal, x => x.Status == "Revisar");
    }
    [Fact]
    public async Task MultipleReferences()
    {
        var note = XElement.Parse(Example("credito")); var g = note.Nodes("gCamDEAsoc").Single(); g.AddAfterSelf(new XElement(g));
        var r = await Compare(Example(), note.ToString()); Assert.Contains(r.Compared.Issues, i => i.Code == "2415");
        Assert.DoesNotContain(r.Fiscal, x => x.Description.StartsWith("2441"));
        var two = "<env>" + Example("usd") + Example() + "</env>";
        r = await Compare(two, Example("parcial")); Assert.Single(r.Fiscal, x => x.Field.EndsWith("CDC asociado"));
        var duplicate = "<env>" + Example("credito") + Example("credito") + "</env>";
        r = await Compare(duplicate, Example("rechazo")); Assert.DoesNotContain(r.Fiscal, x => x.Status == "Vinculado");
    }
    [Fact]
    public async Task Security()
    {
        foreach (var s in new[] { "<DE>", "<!DOCTYPE r [<!ENTITY a SYSTEM 'file:///etc/passwd'>]><r>&a;</r>", new string('x', 2097153), string.Concat(Enumerable.Repeat("<a>", 60)) + string.Concat(Enumerable.Repeat("</a>", 60)) })
            Assert.Equal(HttpStatusCode.BadRequest, (await Send(s)).StatusCode);
        var x = Example("firma").Replace("example.invalid", "127.0.0.1").Replace("</rDE>", "<Token>MASKME</Token><CSC>MASKME</CSC><PrivateKey>MASKME</PrivateKey><dMsgRes>CSC=MASKME</dMsgRes></rDE>");
        var r = await Analyze(x); foreach (var category in new[] { "Firma", "QR", "XSD" }) Assert.Contains(r.Issues, i => i.Category == category);
        Assert.DoesNotContain("MASKME", System.Text.Json.JsonSerializer.Serialize(r));
        Assert.DoesNotContain("127.0.0.1", r.Xml);
        var soap = "<s:Envelope xmlns:s='urn:demo'><s:Body>" + Example("xsd").Replace("<rDE ", "<rDE xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance' xsi:schemaLocation='urn:x file:///etc/passwd' ") + "</s:Body></s:Envelope>";
        Assert.Contains((await Analyze(soap)).Issues, i => i.Category == "XSD" && i.Message.Contains("línea"));
    }
    sealed class SignedTest(XmlDocument xml, XmlElement el) : SignedXml(xml)
    {
        public override XmlElement GetIdElement(XmlDocument document, string idValue) => el;
    }
    [Fact]
    public async Task Signature()
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=Demo", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = req.CreateSelfSigned(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var xml = new XmlDocument { PreserveWhitespace = true }; xml.LoadXml(Example());
        var de = (XmlElement)xml.GetElementsByTagName("DE")[0]; var id = de.GetAttribute("Id");
        var signer = new SignedTest(xml, de) { SigningKey = rsa };
        var reference = new Reference("#" + id) { DigestMethod = SignedXml.XmlDsigSHA256Url };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform()); reference.AddTransform(new XmlDsigExcC14NTransform());
        signer.AddReference(reference); signer.KeyInfo.AddClause(new KeyInfoX509Data(cert)); signer.ComputeSignature();
        xml.DocumentElement.AppendChild(xml.ImportNode(signer.GetXml(), true));
        string Hex(string v) => Convert.ToHexString(Encoding.UTF8.GetBytes(v));
        var qr = $"https://ekuatia.set.gov.py/consultas-test/qr?nVersion=150&Id={id}&dFeEmiDE={Hex("2026-01-01T10:00:00")}&dRucRec=99999992&dTotGralOpe=220&dTotIVA=20&cItems=1&DigestValue={Hex(Convert.ToBase64String(reference.DigestValue))}&IdCSC=0001&cHashQR={new string('0', 64)}";
        var container = xml.CreateElement("gCamFuFD", de.NamespaceURI); var data = xml.CreateElement("dCarQR", de.NamespaceURI); data.InnerText = qr; container.AppendChild(data); xml.DocumentElement.AppendChild(container);
        var r = await Analyze(xml.OuterXml);
        Assert.DoesNotContain(r.Issues, i => i.Level == "Error");
        var checks = Assert.Single(r.Sifen.Documents).Checks;
        foreach (var mark in new[] { "Integridad", "XSD", "QR", "vigente" }) Assert.Contains(checks, x => x.Contains(mark));
        Assert.DoesNotContain("X509Certificate", r.Xml); Assert.DoesNotContain("IdCSC=", r.Xml);
        Assert.Contains((await Analyze(xml.OuterXml.Replace("Producto simulado", "Alterado"))).Issues, i => i.Category == "Firma");
        Assert.Contains((await Analyze(xml.OuterXml.Replace("cItems=1", "cItems=2"))).Issues, i => i.Category == "QR");
    }

    [Fact]
    public async Task EventRequest()
    {
        var xml = "<rGesEve><rEve Id='1'><dFecFirma>fecha</dFecFirma><dVerFor>150</dVerFor><gGroupTiEvt><rGeVeCan><Id>123</Id><mOtEve>Simulado</mOtEve></rGeVeCan></gGroupTiEvt></rEve></rGesEve>";
        var r = await Analyze(xml);
        Assert.Contains(r.Issues, x => x.Level == "Evento" && x.Message.Contains("sin confirmación"));
        Assert.Contains(r.Issues, x => x.Code == "4001");
        Assert.Contains(r.Issues, x => x.Message.Contains("Fecha de firma"));
    }
    [Fact]
    public async Task AmbiguousResponse()
    {
        var r = await Compare(Example("credito"), Example("rechazo").Replace("</id>", "</id><id>otro</id>"));
        Assert.DoesNotContain(r.Fiscal, x => x.Status == "Vinculado");
    }
    [Fact]
    public async Task Historical()
    {
        var r = await Analyze(Edit(Example("iva"), ("dFeEmiDE", "2020-01-01T12:00:00")));
        Assert.DoesNotContain(r.Issues, x => x.Code is "1911" or "1921");
        Assert.Contains(r.Sifen.Documents.Single().Skipped, x => x.Contains("NT 13"));
    }

    [Theory]
    [InlineData("AA", false)]
    [InlineData("aa", true)]
    [InlineData("ABC", true)]
    public async Task Series(string series, bool error)
    {
        var xml = Example().Replace("<dFeIniT>", $"<dSerieNum>{series}</dSerieNum><dFeIniT>");
        Assert.Equal(error, (await Analyze(xml)).Issues.Any(x => x.Field == "dSerieNum" && x.Category != "XSD"));
    }
    [Fact]
    public async Task SpecialTypes()
    {
        var delivery = await Analyze(Edit(Example(), ("iTiDE", "7"), ("dDesTiDE", "Nota de remisión electrónica")));
        foreach (var code in new[] { "1201", "2351", "1851" }) Assert.Contains(delivery.Issues, x => x.Code == code);
        var purchase = await Analyze(Edit(Example(), ("iTiDE", "4"), ("dDesTiDE", "Autofactura electrónica")));
        foreach (var code in new[] { "1316", "2400" }) Assert.Contains(purchase.Issues, x => x.Code == code);
        Assert.Contains(purchase.Issues, x => x.Field == "dSub10");
    }
    [Fact]
    public async Task CreditLimit()
    {
        var r = await Compare(Example(), Edit(Example("credito"), ("dTotGralOpe", "221")));
        Assert.Contains(r.Fiscal, x => x.Description.StartsWith("2417"));
        r = await Compare(Example(), Edit(Example("credito"), ("cMoneOpe", "USD")));
        Assert.Contains(r.Fiscal, x => x.Description.StartsWith("2438"));
        Assert.DoesNotContain(r.Fiscal, x => x.Description.StartsWith("2417"));
    }
    [Fact]
    public async Task ItemCurrency()
    {
        var xml = Edit(Example("usd"), ("dCondTiCam", "2"), ("dTiCam", null)).Replace("<dTotBruOpeItem>", "<dTiCamIt>7000</dTiCamIt><dTotBruOpeItem>").Replace("</gValorRestaItem>", "<dTotOpeGs>1540000</dTotOpeGs></gValorRestaItem>");
        Assert.DoesNotContain((await Analyze(xml)).Issues, i => i.Code is "1858" or "2386" or "1854");
        var bad = await Analyze(Edit(xml, ("dTotOpeGs", "0")));
        Assert.Contains(bad.Issues, x => x.Code == "2386"); Assert.Contains(bad.Issues, x => x.Code == "1858");
    }
    [Fact]
    public async Task ResponseObservation()
    {
        var observed = await Analyze(Edit(Example("rechazo"), ("dEstRes", "Aprobado con observación"), ("dCodRes", "1005")));
        Assert.Contains(observed.Issues, x => x.Level == "Observación" && x.Code == "1005");
        var conflict = await Analyze(Edit(Example("rechazo"), ("dCodRes", "0260")));
        Assert.Contains(conflict.Sifen.Results, x => x.Outcome.Contains("contradictorio"));
    }
}
