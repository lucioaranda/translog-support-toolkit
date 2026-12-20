using System.Xml;
using System.Xml.Schema;
using System.Security.Cryptography.Xml;
using System.Security.Cryptography.X509Certificates;

public static class DgiSecurity
{
    public const string Ns = "http://cfe.dgi.gub.uy";
    static readonly Dictionary<string, string> Files = new()
    {
        ["CFE"] = "CFEDGI",
        ["ACKCFE"] = "ACKCFE_DGI",
        ["EnvioCFE"] = "EnvioCFE",
        ["Reporte"] = "ReporteDiarioCFE",
        ["ACKSobre"] = "ACKSobre",
        ["ACKRepDiario"] = "ACKRepDiario"
    };
    public static IEnumerable<XElement> Payloads(XElement root) => root.DescendantsAndSelf().Where(x => Files.ContainsKey(x.Name.LocalName) &&
        (x.Name.NamespaceName == Ns || x.Name.NamespaceName == "" && (x.Name.LocalName != "Reporte" || x.Nodes("FechaResumen").Any())) && !x.Ancestors().Any(a => Files.ContainsKey(a.Name.LocalName)));
    static readonly Lazy<XmlSchemaSet> Schemas = new(Build);
    static XmlSchemaSet Build()
    {
        var cache = new Dictionary<string, XmlSchema>();
        XmlSchema Load(string name)
        {
            if (cache.TryGetValue(name, out var found)) return found;
            if (Path.GetFileName(name) != name) throw new InvalidDataException();
            using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Schemas", "Uruguay", name));
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { XmlResolver = null, DtdProcessing = DtdProcessing.Ignore });
            var schema = XmlSchema.Read(reader, null)!;
            cache.Add(name, schema);
            foreach (XmlSchemaExternal link in schema.Includes) link.Schema = Load(link.SchemaLocation!);
            return schema;
        }
        var set = new XmlSchemaSet { XmlResolver = null };
        foreach (var name in Files.Values) set.Add(Load(name + ".xsd"));
        set.Compile();
        return set;
    }
    public static void Inspect(XElement root, IFormFile file)
    {
        foreach (var payload in Payloads(root))
        {
            var issues = new List<Issue>();
            payload.AddAnnotation(issues);
            if (payload.Name.NamespaceName == Ns)
            {
                try
                {
                    using var reader = payload.CreateReader();
                    var settings = new XmlReaderSettings { Schemas = Schemas.Value, ValidationType = ValidationType.Schema, XmlResolver = null, ValidationFlags = XmlSchemaValidationFlags.None };
                    settings.ValidationEventHandler += (_, e) =>
                    {
                        if (issues.Count >= 8) return;
                        var ex = e.Exception;
                        // Never expose parser messages containing values before redaction.
                        issues.Add(new("Error", $"Estructura o valor incompatible con XSD 1.44.2 (línea {ex.LineNumber}, posición {ex.LinePosition}).", "XSD", Path: payload.Name.LocalName, Recommendation: "Verificar orden, tipo y obligatoriedad en el esquema local.", Source: DgiCatalog.Schema));
                    };
                    using var check = XmlReader.Create(reader, settings);
                    while (check.Read()) { }
                    if (issues.Count == 0) issues.Add(new("Información", "Compatible con XSD local 1.44.2.", "XSD"));
                }
                catch (XmlSchemaException) { issues.Add(new("Advertencia", "No se pudo aplicar el esquema local.", "XSD")); }
            }
            else issues.Add(new("Advertencia", "XSD no aplicado. Falta el espacio de nombres DGI.", "XSD"));
            foreach (var doc in payload.Name.LocalName == "EnvioCFE" ? payload.Elements(payload.Name.Namespace + "CFE") : new[] { payload })
            {
                var sig = doc.Element(XName.Get("Signature", SignedXml.XmlDsigNamespaceUrl));
                string result = sig == null ? "Firma ausente" : doc != root ? "Firma anidada sin verificar" : Verify(file, sig);
                InspectQr(doc, issues);
                issues.Add(new(result.StartsWith("Firma no coincide") ? "Error" : sig == null ? "Advertencia" : "Información", result + ". Sin comprobación de confianza o revocación.", "Firma", Field: "Signature"));
            }
        }
    }
    const string Link = "https://www.efactura.dgi.gub.uy/consultaQR/cfe?";
    static void InspectQr(XElement doc, List<Issue> issues)
    {
        foreach (var text in doc.DescendantNodes().OfType<XText>().Where(x => x.Value.Trim().StartsWith(Link, StringComparison.OrdinalIgnoreCase)))
        {
            var values = text.Value.Trim()[Link.Length..].Split(',');
            var header = doc.Elements().Select(x => x.UyChild("Encabezado")).FirstOrDefault(x => x != null);
            var data = DgiXml.Read(header.UyChild("IdDoc"), header.UyChild("Emisor"), header.UyChild("Totales"));
            var amount = data.Val("TipoCFE") switch { "181" or "281" => 0m, "182" or "282" => data.Num("MntTotRetenido"), "124" or "224" => data.Num("MntTotal"), _ => data.Num("MntPagar") };
            var match = values.Length == 7 && values.Take(4).SequenceEqual(new[] { data.Val("RUCEmisor"), data.Val("TipoCFE"), data.Val("Serie"), data.Val("Nro") }) && decimal.TryParse(values[4], System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var printed) && printed == amount;
            issues.Add(new(match ? "Información" : "Advertencia", match ? "Identidad e importe del QR coinciden. Fecha y hash sin verificar." : "Revisar formato, identidad e importe del QR impreso.", "QR"));
            text.Value = "[QR oculto]";
        }
    }
    static string Verify(IFormFile file, XElement sig)
    {
        XNamespace ds = SignedXml.XmlDsigNamespaceUrl;
        var refs = sig.Descendants(ds + "Reference").ToArray();
        var cert = sig.Descendants(ds + "X509Certificate").FirstOrDefault();
        var transforms = sig.Descendants(ds + "Transform").ToArray();
        if (cert == null || cert.Value.Length > 65536 || (string?)transforms.FirstOrDefault()?.Attribute("Algorithm") != SignedXml.XmlDsigEnvelopedSignatureTransformUrl || refs.Length != 1 || (string?)refs[0].Attribute("URI") != "" || transforms.Length is < 1 or > 2 ||
           transforms.Any(t => t.HasElements || (string?)t.Attribute("Algorithm") is not (SignedXml.XmlDsigEnvelopedSignatureTransformUrl or SignedXml.XmlDsigC14NTransformUrl or SignedXml.XmlDsigExcC14NTransformUrl)) ||
           sig.Descendants(ds + "RetrievalMethod").Any() || sig.Descendants(ds + "Object").Any()) return "Perfil de firma sin verificar";
        try
        {
            using var stream = file.OpenReadStream();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            var xml = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            xml.Load(reader);
            var nodes = xml.GetElementsByTagName("Signature", ds.NamespaceName);
            if (nodes.Count != 1) return "Firma múltiple sin verificar";
            var signed = new SignedXml(xml) { Resolver = null! };
            signed.LoadXml((XmlElement)nodes[0]!);
            var bytes = Convert.FromBase64String(cert.Value);
            if (X509Certificate2.GetCertContentType(bytes) != X509ContentType.Cert) return "Certificado no admitido";
            using var certificate = new X509Certificate2(bytes);
            var validity = DateTime.UtcNow >= certificate.NotBefore.ToUniversalTime() && DateTime.UtcNow <= certificate.NotAfter.ToUniversalTime() ? "dentro" : "fuera";
            return (signed.CheckSignature(certificate, true) ? "Firma íntegra localmente" : "Firma no coincide") + " · certificado " + validity + " de vigencia temporal al analizar";
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return "Firma no verificable"; }
    }
}
