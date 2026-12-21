using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Security.Cryptography.X509Certificates;
using System.Xml;
using System.Xml.Linq;
using System.Text;
using Microsoft.AspNetCore.Http;
using Xunit;
using static SignatureState;

public class UruguaySignatureSecurityTests
{
    static readonly XNamespace Ds = SignedXml.XmlDsigNamespaceUrl;
    static XElement Sign(string xml, int day = -1)
    {
        using var key = RSA.Create(2048);
        var now = DateTimeOffset.UtcNow.AddDays(day);
        using var cert = new CertificateRequest("CN=Demo", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1).CreateSelfSigned(now, now.AddDays(2));
        var doc = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        doc.LoadXml(xml);
        var signed = new SignedXml(doc) { SigningKey = key };
        var reference = new Reference("");
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        signed.AddReference(reference);
        signed.KeyInfo.AddClause(new KeyInfoX509Data(cert));
        signed.ComputeSignature();
        doc.DocumentElement.AppendChild(doc.ImportNode(signed.GetXml(), true));
        return XElement.Parse(doc.OuterXml, LoadOptions.PreserveWhitespace);
    }

    static DgiSignature[] Read(XElement xml)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml.ToString(SaveOptions.DisableFormatting)));
        var root = SafeXml.Load(new FormFile(stream, 0, stream.Length, "original", "demo.xml"));
        Assert.Empty(root.Descendants(Ds + "SignatureValue"));
        return root.Annotations<DgiSignature>().ToArray();
    }
    [Fact]
    public void MisplacedSignatureIsNotAbsent()
    {
        var root = Sign(Cfe);
        var signature = root.Element(Ds + "Signature");
        signature.Remove();
        root.Elements().First().Add(signature);
        Assert.Equal(Indeterminado, Assert.Single(Read(root)).Coverage);
    }
    const string Cfe = "<CFE xmlns='http://cfe.dgi.gub.uy'><eFact>demo</eFact></CFE>";

    [Theory]
    [InlineData(-1, Verificado, "vigente")]
    [InlineData(-5, Invalido, "vencido")]
    [InlineData(3, Invalido, "todavía no vigente")]
    public void CertificateTimeIsIndependent(int day, SignatureState expected, string message)
    {
        var result = Assert.Single(Read(Sign(Cfe, day)));
        Assert.Equal(Verificado, result.DocumentIntegrity);
        Assert.Equal(Verificado, result.SignatureIntegrity);
        Assert.Equal(Verificado, result.Coverage);
        Assert.Equal(expected, result.CertificateTime);
        Assert.Contains(message, result.Reason);
        Assert.All(new[] { result.Trust, result.Revocation, result.SignerIdentity, result.Authorization }, x => Assert.Equal(NoVerificado, x));
    }

    [Fact]
    public void SignedDailyReport()
    {
        var report = Sign("<Reporte xmlns='http://cfe.dgi.gub.uy'><Caratula/></Reporte>");
        Assert.Equal(Verificado, Assert.Single(Read(report)).SignatureIntegrity);
    }

    [Theory]
    [InlineData("SignatureValue")]
    [InlineData("DigestValue")]
    [InlineData("eFact")]
    public void Changed(string field)
    {
        var root = Sign(Cfe);
        var node = root.Descendants().Single(x => x.Name.LocalName == field);
        node.Value = (node.Value.StartsWith("A") ? "B" : "A") + node.Value[1..];
        var result = Assert.Single(Read(root));
        Assert.Equal(Invalido, result.SignatureIntegrity);
        Assert.Equal(Indeterminado, result.DocumentIntegrity);
    }

    [Theory]
    [InlineData("https://example.invalid/", Indeterminado)]
    [InlineData("#missing", Indeterminado)]
    [InlineData("#other", Indeterminado)]
    [InlineData("duplicate", Indeterminado)]
    [InlineData("multiple", Indeterminado)]
    public void UncertainTarget(string variant, SignatureState expected)
    {
        var root = Sign(Cfe);
        if (variant == "multiple") root.Add(new XElement(root.Element(Ds + "Signature")));
        else if (variant == "duplicate")
        {
            root.SetAttributeValue("Id", "same");
            root.Elements().First().SetAttributeValue("Id", "same");
        }
        else
        {
            if (variant == "#other") root.Add(new XElement("Otro", new XAttribute("Id", "other")));
            root.Descendants(Ds + "Reference").Single().SetAttributeValue("URI", variant);
        }
        var result = Assert.Single(Read(root));
        Assert.Equal(expected, result.Coverage);
        Assert.Equal(NoVerificado, result.SignatureIntegrity);
    }

    [Theory]
    [InlineData("SignatureMethod")]
    [InlineData("Transform")]
    [InlineData("DigestMethod")]
    public void Unsupported(string name)
    {
        var root = Sign(Cfe);
        root.Descendants(Ds + name).Single().SetAttributeValue("Algorithm", "urn:demo");
        Assert.Equal(PerfilNoSoportado, Assert.Single(Read(root)).Profile);
    }

    [Fact]
    public void CertificateMissingOrUnreadable()
    {
        var root = Sign(Cfe);
        var node = root.Descendants(Ds + "X509Certificate").Single();
        node.Value = "demo!";
        Assert.Equal(Indeterminado, Assert.Single(Read(root)).SignatureIntegrity);
        node.Remove();
        Assert.Equal(Ausente, Assert.Single(Read(root)).CertificateTime);
    }

    [Fact]
    public void SeparateEnvelopeAndDocuments()
    {
        var envelope = new XElement(XName.Get("EnvioCFE", DgiSecurity.Ns), Sign(Cfe), Sign(Cfe));
        var results = Read(envelope);
        Assert.Equal(3, results.Length);
        Assert.Equal(NoAplicable, results[0].Structure);
        Assert.All(results.Skip(1), x => { Assert.Equal(1, x.Count); Assert.Equal(Indeterminado, x.Coverage); });
        Assert.NotEqual(results[1].Document, results[2].Document);
        results = Read(Sign("<EnvioCFE xmlns='http://cfe.dgi.gub.uy'>" + Cfe + "</EnvioCFE>"));
        Assert.Equal(Verificado, results[0].SignatureIntegrity);
        Assert.Equal(Ausente, results[1].Structure);
        Assert.Equal(NoVerificado, results[1].SignatureIntegrity);
    }
}
