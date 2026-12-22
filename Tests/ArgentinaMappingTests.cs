#nullable enable
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Xunit;

public class ArgentinaMappingTests
{
    static JsonObject Read(string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "../../../../docs/mapping/argentina", file);
        var text = File.ReadAllText(path);
        Assert.DoesNotMatch(@"(?i)\b(Token|Sign|CAE|Password|Authorization)\b|\d{11}|\d{2}-\d{8}-\d", text);
        return JsonNode.Parse(text)!.AsObject();
    }

    static readonly JsonObject Dictionary = Read("field-mapping.json");
    static readonly JsonObject Cases = Read(Dictionary["caseFile"]!.ToString());
    static XElement Request(JsonNode sample) => XElement.Parse(sample["xml"]!.ToString()).Element("FeCAEReq")!;

    [Fact]
    public void EquivalenciasConIdentidadEvidenciaYRutas()
    {
        var ids = new HashSet<string>();
        foreach (var node in Dictionary["mappings"]!.AsArray())
        {
            var row = node!.AsObject();
            Assert.True(ids.Add(row["id"]!.ToString()));
            Assert.Equal("AR", row["country"]!.ToString());
            Assert.Equal("WSFEv1", row["service"]!.ToString());
            var state = row["evidence"]!.ToString();
            Assert.Contains(state, new[] { "observed_match", "catalog_verified", "inferred", "pending", "not_applicable" });
            Assert.NotEmpty(row["transformation"]!.ToString());
            Assert.NotEmpty(row["cases"]!.AsArray());
            Assert.Equal(row["relation"] == null, row["cardinality"] == null);
            foreach (var key in row["cases"]!.AsArray())
            {
                var sample = Cases[key!.ToString()]!;
                var request = Request(sample);
                Assert.Contains(row["voucherTypes"]!.AsArray(), t => t!.ToString() == request.Element("FeCabReq")!.Element("CbteTipo")!.Value);
                if (row["xmlPath"] == null)
                {
                    Assert.Null(row["xmlField"]);
                    Assert.True(state == "not_applicable" || row["relation"] != null);
                    continue;
                }
                var path = row["xmlPath"]!.ToString().Split('/');
                Assert.Equal(row["xmlField"]!.ToString(), path.Last());
                if (state != "pending")
                {
                    Assert.Equal(request.Parent!.Name.LocalName, path.First());
                    Assert.NotNull(path.Skip(1).Aggregate(request.Parent!, (e, name) => e.Element(name)!));
                }
            }
        }
        Assert.NotEmpty(ids);
        foreach (var code in new[] { "RNI", "NR", "RS", "SNA" })
        {
            Assert.True(Dictionary["vatCodes"]!.AsObject().ContainsKey(code));
            Assert.Null(Dictionary["vatCodes"]![code]);
        }
    }

    [Theory]
    [InlineData("fa", 1)]
    [InlineData("nc", 1)]
    [InlineData("fb", 1)]
    [InlineData("nd", 1)]
    [InlineData("lote", 3)]
    public void IdentidadDelLoteYMaestro(string key, int count)
    {
        var sample = Cases[key]!;
        var request = Request(sample);
        var header = request.Element("FeCabReq")!;
        var details = request.Element("FeDetReq")!.Elements("FECAEDetRequest").ToList();
        Assert.Equal(count, (int)header.Element("CantReg")!);
        Assert.Equal(count, details.Count);
        Assert.Equal(Dictionary["voucherCodes"]![sample["code"]!.ToString()]!.ToString(), header.Element("CbteTipo")!.Value);
        var rows = sample["Cabecera"] is JsonArray batch ? batch.ToList() : [sample["Cabecera"]];
        Assert.Equal(count, rows.Count);
        foreach (var row in rows)
        {
            var number = int.Parse((row!["Nro_Factura"] ?? row["Internal_Num"])!.ToString());
            Assert.Equal((int)header.Element("CbteTipo")!, row["Tipo_Cbte_Afip"]!.GetValue<int>());
            Assert.Equal((int)header.Element("PtoVta")!, int.Parse(row["PtoVenta"]!.ToString()));
            var detail = Assert.Single(details, d => (int)d.Element("CbteDesde")! == number);
            Assert.Equal(number, (int)detail.Element("CbteHasta")!);
            var client = sample["Cliente"]!;
            Assert.Equal(row["Client_ID"]!.ToString(), client["Record_ID_Clients"]!.ToString());
            Assert.Equal(Dictionary["vatCodes"]![client["VAT_ID"]!.ToString()]!.ToString(), detail.Element("CondicionIVAReceptorId")!.Value);
            Assert.Equal("PES", detail.Element("MonId")!.Value);
            Assert.Equal(1m, (decimal)detail.Element("MonCotiz")!);
            if (row["Imp_Total_MonLeg"] != null)
            {
                Assert.Equal((decimal)detail.Element("ImpNeto")! + (decimal)detail.Element("ImpIVA")!, (decimal)detail.Element("ImpTotal")!);
                Assert.Equal(row["Imp_Total_MonLeg"]!.ToString(), detail.Element("ImpTotal")!.Value);
            }
        }
    }

    [Fact]
    public void ContrastesYAsociaciones()
    {
        var fa = Cases["fa"]!["Cabecera"]!;
        var nc = Cases["nc"]!;
        var nd = Cases["nd"]!;
        Assert.Equal("USD", fa["Currency_ID"]!.ToString());
        Assert.NotEqual(fa["Pri_Exchange"]!.ToString(), fa["Sec_Exchange"]!.ToString());
        Assert.Equal("EXTRANJERO", Cases["fb"]!["Cliente"]!["Country_ID"]!.ToString());
        Assert.Equal("E", Cases["fb"]!["Cliente"]!["VAT_ID"]!.ToString());
        Assert.NotEqual(nc["Cabecera"]!["Subtotal_Gravado"]!.ToString(), nc["Cabecera"]!["Imp_Gravado"]!.ToString());
        var app = Assert.Single(nc["Aplicaciones"]!.AsArray())!;
        Assert.Equal(nc["Cabecera"]!["ID"]!.ToString(), app["Out_ID"]!.ToString());
        Assert.Equal(fa["CodNum"]!.ToString(), app["CODNUM_IN"]!.ToString());
        Assert.Equal(nc["issuer"]!.ToString(), Request(nc).Descendants("Cuit").Single().Value);
        Assert.Empty(nd["Aplicaciones"]!.AsArray());
        Assert.Equal(nd["Cabecera"]!["FEAR_ASOC_Cbte_Cuit"]!.ToString(), Request(nd).Descendants("Cuit").Single().Value);
        Assert.Equal("12/01/26", nd["Cabecera"]!["Fecha_Pago"]!.ToString());
        Assert.Equal("20260113", Request(nd).Descendants("FchVtoPago").Single().Value);
    }
}
