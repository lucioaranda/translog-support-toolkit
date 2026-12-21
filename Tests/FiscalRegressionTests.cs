using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Http;
using System.Text;

public class FiscalRegressionTests(WebApplicationFactory<Program> app) : IClassFixture<WebApplicationFactory<Program>>
{
    static string Sample(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../frontend/public/examples", name + ".xml"));
    Document Read(string xml, bool reverse = false)
    {
        using var scope = app.Services.CreateScope();
        var profiles = scope.ServiceProvider.GetServices<ICountryAnalyzer>();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        return new Analysis(reverse ? profiles.Reverse() : profiles).Read(new FormFile(stream, 0, stream.Length, "original", "test.xml"));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Priority(bool reverse)
    {
        var r = Read(Sample("uy-factura").Replace("</CFE>", "<Obs><Code>1</Code></Obs></CFE>"), reverse).Report;
        Assert.NotNull(r.Dgi); Assert.Null(r.Arca);
        Assert.Contains(r.Issues, i => i.Category == "Identificación" && i.Level == "Advertencia");
        var mixed = Read(Sample("fase6b-ambiguo"), reverse).Report;
        Assert.Null(mixed.Dgi); Assert.Null(mixed.Sii); Assert.Contains("Ambigua", mixed.Data["Identificación"]);
    }
    [Fact]
    public void DifferentCountries()
    {
        var c = Comparator.Compare(Read(Sample("arca-factura")), Read(Sample("uy-factura")));
        Assert.Null(c.Fiscal); Assert.Contains(c.Rows, r => r.Field == "Identificación" && r.Status == "Revisar");
    }
    [Theory]
    [InlineData("E04", "Firma", false)]
    [InlineData("E03", "CAE", true)]
    [InlineData("E02", "registrado", false)]
    [InlineData("E05", "Formato", false)]
    public void MessageVersion(string code, string meaning, bool cae)
    {
        var r = Read(Sample("uy-rechazado").Replace("E04", code)).Report;
        var i = Assert.Single(r.Issues, x => x.Code == code);
        Assert.Equal("Ejemplo de rechazo", i.Message); Assert.Contains(meaning, i.Description);
        Assert.Contains("v19", i.Source); Assert.Equal(cae, i.Description.Contains("CAE")); Assert.DoesNotContain("CAE", i.Recommendation); Assert.Contains("Glosa diferente", i.Description);
    }
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("2")]
    [InlineData("x")]
    [InlineData("")]
    [InlineData(null)]
    public void Pes(string raw)
    {
        var r = Read(Sample("arca-factura").Replace("<MonCotiz>1</MonCotiz>", raw == null ? "" : $"<MonCotiz>{raw}</MonCotiz>")).Report;
        var i = Assert.Single(r.Issues, x => x.Code == "10039");
        Assert.Equal("Error", i.Level); Assert.Equal(raw ?? "", i.Value); Assert.Equal("1", i.Expected); Assert.EndsWith("/MonCotiz", i.Path); Assert.NotNull(i.Source);
    }
    [Fact]
    public void ValidRates()
    {
        var xml = Sample("arca-factura");
        Assert.DoesNotContain(Read(xml.Replace("MonCotiz>1", "MonCotiz>1.000000")).Report.Issues, i => i.Field == "MonCotiz");
        Assert.DoesNotContain(Read(xml.Replace("PES", "DOL").Replace("<MonCotiz>1</MonCotiz>", "<CanMisMonExt>S</CanMisMonExt>")).Report.Issues, i => i.Code is "10038" or "10039");
        Assert.Contains(Read(xml.Replace("PES", "DOL").Replace("MonCotiz>1", "MonCotiz>0")).Report.Issues, i => i.Code == "10038");
    }
    [Theory]
    [InlineData("FECAESolicitarResponse", false)]
    [InlineData("FECAEARegInformativoResponse", true)]
    [InlineData("FECAEAConsultarResponse", false)]
    [InlineData("Errors", false)]
    public void Service(string service, bool match)
    {
        var r = Read($"<{service}><Err><Code>700</Code><Msg>Local</Msg></Err></{service}>").Report;
        var i = Assert.Single(r.Issues, x => x.Code == "700"); Assert.Equal("Local", i.Message); Assert.Equal(match, i.Source != null); Assert.Equal(match, i.Recommendation != null);
        Assert.DoesNotContain(r.Issues, x => x.Code == "10039");
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WrongNote(bool reverse)
    {
        var a = Read(Sample("arca-factura")); var b = Read(Sample("fase6b-nota"));
        var c = reverse ? Comparator.Compare(b, a) : Comparator.Compare(a, b);
        Assert.DoesNotContain(c.Rows, r => r.Field.Contains("↔")); Assert.Contains(c.Rows, r => r.Description.Contains("incompatible") && r.Status == "Revisar");
    }
    [Fact]
    public void TaxBases()
    {
        var r = Read(Sample("fase6b-base")).Report;
        var i = Assert.Single(r.Issues, x => x.Category == "Bases" && x.Field == "MntNetoIVATasaBasica");
        Assert.Equal("100", i.Value); Assert.Equal("200", i.Expected); Assert.Contains("A112", i.Source);
        Assert.Contains(r.Issues, x => x.Field == "MntIVATasaBasica" && x.Expected == "44" && x.Level == "Advertencia");
    }
    [Fact]
    public void Gross()
    {
        var x = Sample("fase6b-bruto");
        Assert.DoesNotContain(Read(x).Report.Issues, i => i.Category == "Bases");
        Assert.Contains(Read(x.Replace("MontoItem>122", "MontoItem>244")).Report.Issues, i => i.Category == "Bases" && i.Expected == "200");
    }
    [Theory]
    [InlineData("D", "90")]
    [InlineData("R", "110")]
    [InlineData("X", null)]
    public void Global(string movement, string amount)
    {
        var x = Sample("uy-factura").Replace("</Detalle>", $"</Detalle><DscRcgGlobal><DRG_Item><TpoMovDR>{movement}</TpoMovDR><ValorDR>10</ValorDR><IndFactDR>3</IndFactDR></DRG_Item></DscRcgGlobal>");
        Assert.Contains(Read(x).Report.Issues, i => i.Category == "Bases" && i.Expected == amount && i.Level == (amount == null ? "Información" : "Advertencia"));
    }
    [Fact]
    public void Mixed()
    {
        var x = Sample("uy-factura").Replace("</Detalle>", "<Item><IndFact>2</IndFact><MontoItem>50</MontoItem></Item></Detalle>").Replace("</Totales>", "<IVATasaMin>10</IVATasaMin></Totales>");
        var issues = Read(x).Report.Issues;
        Assert.Contains(issues, i => i.Category == "Bases" && i.Field == "MntIVATasaMin" && i.Expected == "5");
        Assert.DoesNotContain(issues, i => i.Category == "Bases" && i.Field == "MntNetoIVATasaBasica");
    }
    [Theory]
    [InlineData("", true)]
    [InlineData("<dDesDisRec/>", true)]
    [InlineData("<dDesDisRec>Ejemplo</dDesDisRec>", false)]
    public void District(string description, bool warning)
    {
        var r = Read(Sample("fase6b-distrito").Replace("</gDatRec>", description + "</gDatRec>")).Report;
        Assert.Equal(warning, r.Issues.Any(i => i.Field == "dDesDisRec" && i.Source.Contains("NT 28") && i.Path.EndsWith("/gDatRec/dDesDisRec")));
        Assert.Contains(r.Sifen.Documents.Single().Skipped, s => s.Contains("territorial"));
    }
    [Theory]
    [InlineData("2024-02-01", "01/01/2024")]
    [InlineData("2025-01-01", "01/01/2025")]
    [InlineData("", null)]
    public void History(string date, string start)
    {
        var r = Read($"<rProtDe><dFecProc>{date}T10:00:00</dFecProc><dCodRes>1321</dCodRes><dMsgRes>Ejemplo</dMsgRes></rProtDe>").Report;
        var i = Assert.Single(r.Issues, x => x.Code == "1321"); Assert.Equal("Ejemplo", i.Message);
        if (start == null) Assert.Null(i.Source); else Assert.Contains(start, i.Source);
    }
    [Fact]
    public void Repeated()
    {
        var x = Sample("fase6b-repetido"); var a = Read(x);
        var r = Comparator.Compare(a, Read(Sample("fase6b-intercambio")));
        Assert.Equal(2, r.Fiscal.Count(i => i.Field.EndsWith("QtyItem") && i.Status == "Diferente"));
        var literal = Comparator.Compare(a, Read(x.Replace("QtyItem>1<", "QtyItem>1.00<")));
        Assert.Contains(literal.Rows, i => i.Field.EndsWith("QtyItem") && i.Status == "Diferente");
        Assert.DoesNotContain(literal.Fiscal, i => i.Field.EndsWith("QtyItem") && i.Status != "Igual");
    }
    [Theory]
    [InlineData("<Obs><Code>1</Code></Obs>")]
    [InlineData("<Errors><Err><Code>700</Code></Err></Errors>")]
    [InlineData("<Response><Total>1</Total></Response>")]
    [InlineData("<DTE xmlns='http://cfe.dgi.gub.uy'/>")]
    public void NoGuess(string xml)
    {
        var r = Read(xml).Report;
        Assert.Equal("Sin identificar", r.Country);
        Assert.Null(r.Arca); Assert.Null(r.Sii);
    }
    [Fact]
    public void HistoryConflict()
    {
        var r = Read("<gResProcEV><dCodRes>1321</dCodRes><dFecProc>2025-01-01T10:00:00</dFecProc></gResProcEV>").Report;
        var i = Assert.Single(r.Issues, x => x.Code == "1321");
        Assert.Null(i.Source); Assert.Contains("contexto", i.Description);
    }
    [Fact]
    public void IncompleteDistrict()
    {
        var x = Sample("py-factura").Replace("</gDatRec>", "<dDesDisRec>Ejemplo</dDesDisRec></gDatRec>");
        Assert.Contains(Read(x).Report.Issues, i => i.Field == "cDisRec" && i.Level == "Advertencia" && i.Message.Contains("histórica"));
        Assert.DoesNotContain(Read(Sample("py-factura")).Report.Issues, i => i.Field is "cDisRec" or "dDesDisRec");
    }
    [Fact]
    public void RepeatedMultiplicity()
    {
        var single = Read(Sample("cl-factura")); var two = Read(Sample("fase6b-repetido"));
        Assert.Contains(Comparator.Compare(single, two).Fiscal, r => r.Status == "Adicional" && r.Field.EndsWith("QtyItem"));
        Assert.Contains(Comparator.Compare(two, single).Fiscal, r => r.Status == "Faltante" && r.Field.EndsWith("QtyItem"));
        var duplicate = Sample("fase6b-repetido").Replace("NroLinDet>2", "NroLinDet>1");
        Assert.Contains(Comparator.Compare(Read(duplicate), Read(duplicate.Replace("P1", "P2"))).Fiscal, r => r.Status == "Revisión manual" && r.Description.Contains("ambigua"));
    }
    [Fact]
    public void UnsupportedTax()
    {
        var r = Read(Sample("fase6b-base").Replace("IndFact>3", "IndFact>4")).Report;
        var i = Assert.Single(r.Issues, x => x.Category == "Bases"); Assert.Equal("Información", i.Level); Assert.Null(i.Expected);
    }
    [Theory]
    [InlineData("E20", "Orden de compra")]
    [InlineData("E24", "precios")]
    [InlineData("E27", "Reservado")]
    public void Commercial(string code, string expected)
    {
        var i = Assert.Single(Read(Sample("uy-rechazado").Replace("E04", code)).Report.Issues, x => x.Code == code);
        Assert.Contains("Receptor comercial", i.Description); Assert.Contains(expected, i.Description); Assert.Contains("v19", i.Source);
    }
    [Fact]
    public void IncompatibleIssuer()
    {
        var a = Sample("arca-factura").Replace("<FeCAEReq>", "<Auth><Cuit>00000000000</Cuit></Auth><FeCAEReq>");
        var b = Sample("arca-nota").Replace("<Nro>503", "<Cuit>11111111111</Cuit><Nro>503");
        var c = Comparator.Compare(Read(a), Read(b));
        Assert.Contains(c.Rows, r => r.Description.Contains("incompatible")); Assert.DoesNotContain(c.Rows, r => r.Field.Contains("↔"));
    }
}
