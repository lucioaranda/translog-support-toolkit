using System.Xml;
using static SignatureState;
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
        int index = 0;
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
            var path = $"{payload.Name.LocalName}[{++index}]";
            void Record(XElement doc, string label)
            {
                var result = Verify(root, doc, label, file);
                payload.AddAnnotation(result);
                var level = result.SignatureIntegrity == Invalido ? "Error" :
                    result.SignatureIntegrity == Verificado && result.CertificateTime == Verificado ? "Información" : "Advertencia";
                issues.Add(new(level, result.Reason + ". Sin comprobación de confianza, revocación, titularidad ni autorización fiscal.", "Firma", label, "Signature", label + "/Signature"));
            }
            Record(payload, path);
            if (payload.Name.LocalName == "EnvioCFE")
            {
                int i = 0;
                foreach (var doc in payload.Elements(payload.Name.Namespace + "CFE"))
                {
                    Record(doc, $"{path}/CFE[{++i}]");
                    InspectQr(doc, issues);
                }
            }
            else InspectQr(payload, issues);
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
    // Solo se atribuye cobertura a una raíz completa con firma directa y única.
    static DgiSignature Verify(XElement root, XElement doc, string label, IFormFile file)
    {
        XNamespace ds = SignedXml.XmlDsigNamespaceUrl;
        var signs = doc.Elements(ds + "Signature").ToArray();
        var result = new DgiSignature(label, signs.Length, "Firma ausente");
        if (signs.Length == 0 && doc.Name.LocalName != "EnvioCFE" && doc.Descendants(ds + "Signature").Any())
            return result with { Coverage = Indeterminado, Reason = "Firma interna fuera de la posición esperada" };
        if (signs.Length == 0)
            return doc.Name.LocalName == "EnvioCFE"
                ? result with { Structure = NoAplicable, Reason = "Sin firma directa de sobre. Revisar cada CFE" }
                : result with { Structure = Ausente };
        if (signs.Length != 1 || doc.Descendants(ds + "Signature").Skip(1).Any())
            return result with { Coverage = Indeterminado, Reason = "Firmas múltiples. Cobertura ambigua" };
        if (doc != root)
            return result with { Coverage = Indeterminado, Reason = "Firma anidada sin verificar en el contexto original" };
        if (root.DescendantsAndSelf().Attributes().Where(a => a.Name.LocalName.Equals("id", StringComparison.OrdinalIgnoreCase))
            .GroupBy(a => a.Value).Any(g => g.Count() > 1))
            return result with { Coverage = Indeterminado, Reason = "Identificadores duplicados" };

        var sig = signs[0];
        if (sig.Elements(ds + "SignedInfo").ToArray() is not [var info] ||
            sig.Elements(ds + "SignatureValue").ToArray() is not [var value] || value.HasElements ||
            sig.Descendants(ds + "Reference").ToArray() is not [var reference] || reference.Parent != info ||
            reference.Elements(ds + "DigestValue").ToArray() is not [var digest] || digest.HasElements)
            return result with { Structure = Invalido, Reason = "Estructura de firma incompleta o ambigua" };
        if ((string?)reference.Attribute("URI") != "" || sig.Descendants(ds + "Object").Any() ||
            sig.Descendants(ds + "RetrievalMethod").Any() || root.Descendants().Any(x => x.Name.LocalName == "Adenda"))
            return result with { Coverage = Indeterminado, Reason = "Referencia o alcance fuera del perfil de raíz completa" };

        static string? Algorithm(XElement parent, XName name) =>
            parent.Elements(name).ToArray() is [var element] && !element.HasElements ? (string?)element.Attribute("Algorithm") : null;
        static bool Canonical(string? algorithm) => algorithm is SignedXml.XmlDsigC14NTransformUrl or SignedXml.XmlDsigExcC14NTransformUrl;
        var transforms = sig.Descendants(ds + "Transform").ToArray();
        var pair = (Algorithm(info, ds + "SignatureMethod"), Algorithm(reference, ds + "DigestMethod")) switch
        {
            (SignedXml.XmlDsigRSASHA256Url, SignedXml.XmlDsigSHA256Url) => "RSA-SHA256 / SHA256",
            (SignedXml.XmlDsigRSASHA1Url, SignedXml.XmlDsigSHA1Url) => "RSA-SHA1 / SHA1 (histórico)",
            _ => null
        };
        if (pair == null || !Canonical(Algorithm(info, ds + "CanonicalizationMethod")) ||
            reference.Elements(ds + "Transforms").ToArray() is not [var list] ||
            transforms.Length is < 1 or > 2 || list.Elements().Count() != transforms.Length ||
            transforms.Any(t => t.Parent != list || t.HasElements) ||
            (string?)transforms[0].Attribute("Algorithm") != SignedXml.XmlDsigEnvelopedSignatureTransformUrl ||
            transforms.Length == 2 && !Canonical((string?)transforms[1].Attribute("Algorithm")))
            return result with { Profile = PerfilNoSoportado, Reason = "Algoritmo o transformación fuera del perfil local" };

        result = result with { Algorithm = pair, Profile = Verificado };
        if (sig.Descendants(ds + "X509Certificate").ToArray() is not [var cert] || cert.HasElements || cert.Value.Length > 65536)
            return result with { CertificateTime = sig.Descendants(ds + "X509Certificate").Any() ? Indeterminado : Ausente, Reason = "Se requiere un certificado público único y legible" };
        try
        {
            using var stream = file.OpenReadStream();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2097152 });
            var xml = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            xml.Load(reader);
            var nodes = xml.GetElementsByTagName("Signature", ds.NamespaceName);
            if (nodes.Count != 1 || nodes[0]!.ParentNode != xml.DocumentElement)
                return result with { Coverage = Indeterminado, Reason = "Destino original ambiguo" };
            var signed = new SignedXml(xml) { Resolver = null! };
            signed.LoadXml((XmlElement)nodes[0]!);
            result = result with { Structure = Verificado, Coverage = Verificado };
            var bytes = Convert.FromBase64String(cert.Value);
            if (X509Certificate2.GetCertContentType(bytes) != X509ContentType.Cert) throw new FormatException();
            using var certificate = X509CertificateLoader.LoadCertificate(bytes);
            if (!bytes.SequenceEqual(certificate.RawData)) throw new FormatException();
            var now = DateTime.UtcNow;
            var validity = now < certificate.NotBefore.ToUniversalTime() ? "todavía no vigente" :
                now > certificate.NotAfter.ToUniversalTime() ? "vencido" : "vigente";
            result = result with { CertificateTime = validity == "vigente" ? Verificado : Invalido };
            // CheckSignature comprueba conjuntamente SignedInfo y los digest.
            var ok = signed.CheckSignature(certificate, true);
            return result with
            {
                DocumentIntegrity = ok ? Verificado : Indeterminado,
                SignatureIntegrity = ok ? Verificado : Invalido,
                Reason = (ok ? "Firma íntegra localmente" : "Firma no coincide con el documento o la clave") + " · certificado " + validity + " al analizar"
            };
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return result with { SignatureIntegrity = Indeterminado, Reason = "Firma o certificado no interpretable. Integridad sin verificar" };
        }
    }
}
