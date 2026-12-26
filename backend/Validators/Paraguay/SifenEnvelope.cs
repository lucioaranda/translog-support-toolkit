using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;
using System.Xml.Schema;
using System.Text;
using System.Text.RegularExpressions;
using static SifenXml;

public sealed class SifenEnvelope
{
    const string Ns = "http://ekuatia.set.gov.py/sifen/xsd";
    static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Schemas", "Paraguay", "150");
    static readonly Lazy<XmlSchemaSet> Schemas = new(Compile);
    static XmlReaderSettings Settings() => new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2097152 };
    static HashSet<string> Codes(string file)
    {
        using var reader = XmlReader.Create(Path.Combine(Folder, file + ".xsd"), Settings());
        return XElement.Load(reader).Nodes("simpleType").First().Nodes("enumeration").Select(n => (string)n.Attribute("value")!).ToHashSet();
    }
    public static readonly HashSet<string> Country = Codes("Paises_v100"), Currency = Codes("Monedas_v150"), Units = Codes("Unidades_Medida_v141");
    static XmlSchemaSet Compile()
    {
        var local = Directory.GetFiles(Folder, "*.xsd").ToDictionary(f => Path.GetFileName(f), f =>
        {
            using var r = XmlReader.Create(f, Settings()); return XmlSchema.Read(r, null)!;
        });
        foreach (var schema in local.Values)
            foreach (XmlSchemaExternal part in schema.Includes)
                part.Schema = local[Path.GetFileName(part.SchemaLocation!)];
        var set = new XmlSchemaSet { XmlResolver = null };
        set.Add(local["siRecepDE_v150.xsd"]); set.Compile(); return set;
    }
    readonly List<(string category, string field, string path, string detail, string expected)> errors = [];
    readonly List<string> ok = [], skipped = [];
    public void Apply(SifenDocument d, Report r, SifenCatalog catalog)
    {
        d.Checks.AddRange(ok); d.Skipped.AddRange(skipped);
        foreach (var (category, field, path, detail, expected) in errors)
            r.Issues.Add(new("Error", detail, category, d.Number, field, path, Expected: expected, Recommendation: "Revisar " + field + " en el XML original antes de firmar.", Source: category == "XSD" ? "XSD 150 · https://ekuatia.set.gov.py/sifen/xsd/siRecepDE_v150.xsd" : catalog.Source(category == "QR" ? 207 : 35), Origin: "Local · " + category, Cdc: d.Cdc));
    }
    public static void Inspect(XElement root, IFormFile file)
    {
        var envelopes = root.Nodes("rDE").ToList();
        if (envelopes.Count > 100 || envelopes.Any(x => x.Ancestors().Any(p => p.Name.LocalName == "rDE"))) throw new InvalidDataException("Demasiados contenedores o rDE anidados.");
        var xml = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        using var stream = file.OpenReadStream();
        using var reader = XmlReader.Create(stream, Settings()); xml.Load(reader);
        var raw = xml.GetElementsByTagName("rDE", "*").Cast<XmlElement>().ToList();
        foreach (var (wrap, index) in envelopes.Select((w, i) => (w, i)))
        {
            if (wrap.Read("dVerFor") != "150") continue;
            var validation = new SifenEnvelope(); wrap.AddAnnotation(validation);
            validation.Schema(wrap);
            if (wrap.Elements().Count(x => x.Name.LocalName == "DE") != 1) { validation.skipped.Add("Firma y QR sin DE único."); continue; }
            validation.Signature(wrap, raw[index]); validation.Qr(wrap);
        }
    }
    void Schema(XElement wrap)
    {
        if (wrap.Name.NamespaceName != Ns)
        {
            errors.Add(("XSD", "rDE", PathOf(wrap), "Espacio de nombres incompatible.", Ns)); return;
        }
        try
        {
            var set = Schemas.Value;
            wrap.Validate((XmlSchemaElement)set.GlobalElements[new XmlQualifiedName("rDE", Ns)]!, set, (node, e) =>
            {
                if (errors.Count >= 30) return;
                var el = node as XElement ?? (node as XAttribute)?.Parent ?? wrap;
                var line = (IXmlLineInfo)el;
                var name = el.Name.LocalName;
                // Solo se muestran identificadores del esquema local, nunca el valor rechazado.
                var expected = "Tipo, orden o cardinalidad del XSD 150";
                var m = Regex.Match(e.Message, @"expected: '([a-zA-Z0-9_]+)");
                if (m.Success) expected = "Se esperaba " + m.Groups[1].Value;
                errors.Add(("XSD", name, PathOf(el), $"XSD 150 · {name}, línea {line.LineNumber}, posición {line.LinePosition}. {expected}.", expected));
            });
            if (errors.Count == 0) ok.Add("XSD · rDE conforme a la copia local 150."); else if (errors.Count == 30) skipped.Add("XSD limitado a los primeros 30 hallazgos.");
        }
        catch (Exception ex) when (ex is XmlSchemaException or InvalidOperationException or IOException) { skipped.Add("XSD no disponible o no compilable."); }
    }
    sealed class LocalSignature(XmlDocument xml, XmlElement de) : SignedXml(xml)
    {
        public override XmlElement? GetIdElement(XmlDocument? document, string idValue) => de.GetAttribute("Id") == idValue ? de : null;
    }
    void Signature(XElement wrap, XmlElement raw)
    {
        skipped.Add("Sin verificación de cadena de confianza, revocación ni titularidad.");
        var sign = wrap.Elements().FirstOrDefault(n => n.Name.LocalName == "Signature");
        if (sign == null) { skipped.Add("Firma ausente. Integridad no verificada."); return; }
        ok.Add("Firma presente.");
        var de = wrap.Elements().First(x => x.Name.LocalName == "DE");
        var id = (string?)de.Attribute("Id");
        XNamespace ds = SignedXml.XmlDsigNamespaceUrl;
        var info = sign.Element(ds + "SignedInfo");
        var reference = info?.Element(ds + "Reference");
        var cert = sign.Element(ds + "KeyInfo")?.Element(ds + "X509Data")?.Element(ds + "X509Certificate");
        string? Alg(XElement? e) => (string?)e?.Attribute("Algorithm");
        var transforms = reference?.Element(ds + "Transforms")?.Elements().ToArray() ?? [];
        var path = PathOf(sign);
        if (id?.Length != 44 || wrap.AncestorsAndSelf().Last().DescendantsAndSelf().Attributes().Count(a => a.Name.LocalName.Equals("id", StringComparison.OrdinalIgnoreCase) && a.Value == id) != 1 ||
           sign.Name != ds + "Signature" || wrap.Nodes("Signature").Count() != 1 || sign.Nodes("SignedInfo").Count() != 1 || sign.Nodes("Reference").Count() != 1 ||
           (string?)reference?.Attribute("URI") != "#" + id || sign.Nodes("Object", "RetrievalMethod", "KeyValue", "Manifest").Any() ||
           Alg(info?.Element(ds + "CanonicalizationMethod")) != SignedXml.XmlDsigCanonicalizationUrl ||
           Alg(info?.Element(ds + "SignatureMethod")) != SignedXml.XmlDsigRSASHA256Url || Alg(reference?.Element(ds + "DigestMethod")) != SignedXml.XmlDsigSHA256Url ||
           transforms.Length != 2 || transforms.Any(t => t.HasElements || t.Name != ds + "Transform") || Alg(transforms[0]) != SignedXml.XmlDsigEnvelopedSignatureTransformUrl || Alg(transforms[1]) != SignedXml.XmlDsigExcC14NTransformUrl ||
           cert == null || cert.Value.Length > 32768 || sign.Nodes("X509Certificate").Count() != 1 || sign.Element(ds + "SignatureValue") == null || reference?.Element(ds + "DigestValue") == null)
        {
            errors.Add(("Firma", "Signature", path, "Referencia, estructura o algoritmos de firma incompatibles.", "Referencia local única a DE, RSA-SHA256, C14N, certificado y valores de firma.")); return;
        }
        try
        {
            var der = Convert.FromBase64String(cert.Value);
            if (X509Certificate2.GetCertContentType(der) != X509ContentType.Cert) throw new FormatException();
            using var certificate = X509CertificateLoader.LoadCertificate(der);
            if (!der.SequenceEqual(certificate.RawData)) throw new FormatException();
            var signed = new LocalSignature(raw.OwnerDocument!, raw.ChildNodes.OfType<XmlElement>().Single(x => x.LocalName == "DE")) { Resolver = null! };
            signed.LoadXml(raw.ChildNodes.OfType<XmlElement>().Single(x => x.LocalName == "Signature"));
            ok.Add("Estructura de firma reconocida.");
            if (SifenValidator.Time(de.Read("dFecFirma")) is { } date)
            {
                var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Asuncion");
                var utc = TimeZoneInfo.ConvertTimeToUtc(date, zone);
                if (utc < certificate.NotBefore.ToUniversalTime() || utc > certificate.NotAfter.ToUniversalTime()) errors.Add(("Firma", "dFecFirma", path, "Fecha de firma fuera de vigencia del certificado.", "Fecha dentro de vigencia."));
                else ok.Add("Certificado vigente en la fecha declarada de firma.");
            }
            else skipped.Add("Vigencia sin fecha de firma comprobable.");
            if (signed.CheckSignature(certificate, true)) ok.Add("Integridad criptográfica verificada con el certificado incluido.");
            else errors.Add(("Firma", "SignatureValue", path, "Falló la verificación criptográfica.", "Firma y digest coincidentes."));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { errors.Add(("Firma", "Signature", path, "No se pudo verificar la firma o leer el certificado.", "XMLDSig y certificado público DER compatibles.")); }
    }
    void Qr(XElement wrap)
    {
        skipped.Add("Hash QR y vigencia del CSC sin verificar. No se utiliza el secreto.");
        var qr = wrap.Nodes("dCarQR").FirstOrDefault();
        if (qr == null) { skipped.Add("Sin dCarQR."); return; }
        void Bad(string field) => errors.Add(("QR", field, PathOf(qr), "Parámetro o formato QR inconsistente · " + field, "MT 150 §13.8 y datos del DE"));
        if (qr.Value.Length > 4096 || !Uri.TryCreate(qr.Value, UriKind.Absolute, out var u) || u.Scheme != "https" || u.Host != "ekuatia.set.gov.py" || !u.IsDefaultPort || u.UserInfo != "" || u.Fragment != "" || u.AbsolutePath is not ("/consultas/qr" or "/consultas-test/qr")) { Bad("dCarQR"); return; }
        var q = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(u.Query);
        var before = errors.Count;
        var d = wrap.Nodes("DE").First();
        string Hex(string s) => Convert.ToHexString(Encoding.UTF8.GetBytes(s));
        var rec = d.Get("dRucRec") != "" ? "dRucRec" : "dNumIDRec";
        var values = new Dictionary<string, string> { { "nVersion", "150" }, { "Id", (string?)d.Attribute("Id") ?? "" }, { "dFeEmiDE", Hex(d.Get("dFeEmiDE")) }, { rec, d.Get(rec) }, { "dTotGralOpe", d.Get("dTotGralOpe") is { Length: > 0 } total ? total : "0" }, { "dTotIVA", d.Get("dTotIVA") is { Length: > 0 } iva ? iva : "0" }, { "cItems", d.Nodes("gCamItem").Count().ToString() }, { "DigestValue", Hex(wrap.Get("DigestValue")) } };
        foreach (var (k, v) in values)
            if (!q.TryGetValue(k, out var value) || value.Count != 1 || v == "" || !v.Equals(value.ToString(), k is "DigestValue" or "dFeEmiDE" ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) Bad(k);
        if (!Regex.IsMatch(q.GetValueOrDefault("IdCSC").ToString(), @"\A[0-9]{4}\z")) Bad("IdCSC");
        if (!Regex.IsMatch(q.GetValueOrDefault("cHashQR").ToString(), @"\A[0-9a-fA-F]{64}\z")) Bad("cHashQR");
        if (q.Count != 10) Bad("dCarQR");
        if (before == errors.Count) ok.Add("QR · estructura y parámetros públicos coincidentes.");
    }
}
