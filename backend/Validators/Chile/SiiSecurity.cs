using System.Xml;
using System.Xml.Schema;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using static SiiXml;

public static class SiiSecurity
{
    static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Schemas", "Chile");
    static XmlReaderSettings Settings() => new() { XmlResolver = null, DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 2097152 };
    static HashSet<string> Codes(string name)
    {
        using var r = XmlReader.Create(Path.Combine(Folder, "SiiTypes_v10.xsd"), Settings());
        return XElement.Load(r).Nodes("simpleType").Single(n => (string?)n.Attribute("name") == name).Nodes("enumeration").Select(n => (string)n.Attribute("value")!).ToHashSet();
    }
    public static readonly HashSet<string> Tax = Codes("ImpAdicDTEType"), Money = Codes("TipMonType");
    static XmlSchemaSet Compile(string file)
    {
        var local = Directory.GetFiles(Folder, "*.xsd").ToDictionary(f => Path.GetFileName(f), f =>
        {
            if (file is "Recibos_v10" or "EnvioRecibos_v10" && Path.GetFileName(f) == "SiiTypes_v10.xsd") f = Path.Combine(Folder, "Recibos", "SiiTypes_v10.xsd");
            using var reader = XmlReader.Create(f, Settings()); return XmlSchema.Read(reader, null)!;
        });
        foreach (var s in local.Values) foreach (XmlSchemaExternal part in s.Includes) part.Schema = local[Path.GetFileName(part.SchemaLocation!)];
        var schemas = new XmlSchemaSet { XmlResolver = null }; schemas.Add(local[file + ".xsd"]); schemas.Compile(); return schemas;
    }
    static readonly Dictionary<string, Lazy<XmlSchemaSet>> Profiles = new()
    {
        ["DTE"] = new(() => Compile("DTE_v10")),
        ["EnvioDTE"] = new(() => Compile("EnvioDTE_v10")),
        ["EnvioBOLETA"] = new(() => Compile("EnvioBOLETA_v11")),
        ["RespuestaDTE"] = new(() => Compile("RespuestaEnvioDTE_v10")),
        ["RESULTADO_ENVIO"] = new(() => Compile("RespSII_v10")),
        ["Recibo"] = new(() => Compile("Recibos_v10")),
        ["EnvioRecibos"] = new(() => Compile("EnvioRecibos_v10"))
    };
    const string Source = "Esquemas SII · https://www.sii.cl/servicios_online/3532-formato_xml-3811.html";
    static string? Identity(XElement? d)
    {
        if (d == null) return null;
        var h = d.Cl("Encabezado"); var id = h.Cl("IdDoc");
        return ValidRut(h.Cl("Emisor").Read("RUTEmisor")) && Folio(id.Read("Folio")) && Regex.IsMatch(id.Read("TipoDTE"), "^[0-9]{2,3}$") ? Key(d) : null;
    }
    static void Schema(XElement root, List<Issue> issues)
    {
        if (!Profiles.TryGetValue(root.Name.LocalName, out var profile))
        {
            issues.Add(new("Información", "XSD no aplicado al contenedor.", "XSD")); return;
        }
        var set = profile.Value;
        if (!set.Contains(root.Name.NamespaceName) || !set.GlobalElements.Contains(new XmlQualifiedName(root.Name.LocalName, root.Name.NamespaceName)))
        {
            issues.Add(new("Error", "Espacio de nombres incompatible con el XSD de " + root.Name.LocalName, "XSD", Field: "xmlns", Source: Source)); return;
        }
        // Nunca propagar mensajes del motor que puedan repetir secretos del XML.
        new XDocument(root).Validate(set, (sender, args) =>
        {
            if (issues.Count >= 50) return;
            var n = sender as XElement ?? (sender as XAttribute)?.Parent;
            var line = n as IXmlLineInfo;
            var restriction = args.Exception.SourceSchemaObject switch
            {
                XmlSchemaElement element => element.Name ?? element.RefName.Name,
                XmlSchemaAttribute attribute => attribute.Name,
                XmlSchemaType named => named.Name,
                _ => null
            };
            var d = n?.AncestorsAndSelf().FirstOrDefault(a => a.Name.LocalName is "Documento" or "Exportaciones" or "Liquidacion");
            issues.Add(new("Error", $"XSD · {n?.Name.LocalName} · línea {line?.LineNumber}, posición {line?.LinePosition}", "XSD", Identity(d), n?.Name.LocalName, PathOf(n), Expected: restriction ?? "Tipo, orden y cardinalidad del esquema " + root.Name.LocalName, Recommendation: "Revisar el elemento y sus hijos en el esquema local.", Source: Source));
        });
        if (issues.Count == 0) issues.Add(new("Información", "XSD conforme al esquema local de " + root.Name.LocalName, "XSD", Source: Source));
        if (issues.Count == 50) issues.Add(new("Advertencia", "Se muestran los primeros 50 errores XSD.", "XSD"));
    }
    public static void Inspect(XElement root, IFormFile file)
    {
        if (!Profiles.ContainsKey(root.Name.LocalName) && !root.Nodes("DTE", "EnvioDTE", "EnvioBOLETA", "SetDTE", "TipoDTE", "RESP_HDR", "RESULTADO_ENVIO").Any()) return;
        var issues = new List<Issue>(); root.AddAnnotation(issues);
        var wraps = root.Nodes("DTE", "EnvioDTE", "EnvioBOLETA").ToArray();
        if (root.Nodes("DTE").Take(101).Count() > 100 || root.Nodes("DD").Take(101).Count() > 100 || root.Nodes("SetDTE").Take(101).Count() > 100 || root.Nodes("RUTEmisor", "TipoDTE", "Folio", "RUTEMISOR", "TIPODTE", "FOLIO", "VlrCodigo", "NmbItem", "TRACKID", "TpoDocRef", "FolioRef", "TpoImpD", "TipoImp", "TpoImp").Any(n => n.Value.Length > 512)) throw new InvalidDataException("Límite de documentos o identificadores SII excedido.");
        if (root.Nodes("SetDTE", "EnvioBOLETA", "EnvioDTE").Any(x => x.Ancestors().Any(a => a.Name.LocalName == x.Name.LocalName))) throw new InvalidDataException("Envíos SII anidados.");
        if (wraps.Length > 101 || root.Nodes("DTE").Any(x => x.Ancestors().Any(a => a.Name.LocalName == "DTE"))) throw new InvalidDataException("Demasiados documentos o DTE anidados.");
        Schema(root, issues);
        foreach (var n in root.Nodes("Signature", "CAF", "TED")) n.AddAnnotation(new SiiFingerprint(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(n.ToString(SaveOptions.DisableFormatting))))));
        if (wraps.Length == 0) return;
        using var stream = file.OpenReadStream(); using var buffer = new MemoryStream(); stream.CopyTo(buffer); buffer.Position = 0;
        using var reader = XmlReader.Create(buffer, Settings());
        var xml = new XmlDocument { PreserveWhitespace = true, XmlResolver = null }; xml.Load(reader);
        var all = xml.GetElementsByTagName("*").Cast<XmlElement>().ToArray();
        if (all.Count(e => e.LocalName is "DTE" or "EnvioDTE" or "EnvioBOLETA") != wraps.Length) throw new InvalidDataException("Contenedor firmado ambiguo.");
        var ids = all.SelectMany(e => e.Attributes.Cast<XmlAttribute>()).Where(a => a.LocalName.Equals("id", StringComparison.OrdinalIgnoreCase)).ToLookup(a => a.Value);
        var duplicate = ids.Any(g => g.Count() > 1);
        if (duplicate) issues.Add(new("Error", "Identificadores XML duplicados. Verificación bloqueada.", "Firma"));
        int index = 0;
        foreach (var w in all.Where(e => e.LocalName is "DTE" or "EnvioDTE" or "EnvioBOLETA"))
        {
            var wrap = wraps[index++];
            var number = w.LocalName == "DTE" ? Identity(Bodies(wrap).FirstOrDefault()) : null;
            var children = w.ChildNodes.OfType<XmlElement>().ToArray();
            var targets = children.Where(n => w.LocalName == "DTE" ? n.LocalName is "Documento" or "Exportaciones" or "Liquidacion" : n.LocalName == "SetDTE").ToArray();
            var signs = children.Where(n => n.LocalName == "Signature").ToArray();
            var id = targets.FirstOrDefault()?.GetAttribute("ID") ?? "";
            void Log(string level, string msg) => issues.Add(new(level, w.LocalName + " · " + msg, "Firma", number, Field: "Signature", Path: PathOf(wrap) + "/Signature", Source: "Instructivo de emisión · " + SiiCatalog.Base + "instructivo_emision.pdf#page=26"));
            if (signs.Length == 0) { Log("Advertencia", "Firma ausente, integridad no verificada."); continue; }
            if ((w.LocalName == "DTE" && wrap.Ancestors().Any(a => a.Name.LocalName == "SetDTE") && wrap.Parent?.Name.LocalName != "SetDTE") || duplicate || targets.Length != 1 || signs.Length != 1 || id == "" || ids[id].Count() != 1 || targets[0].NamespaceURI != w.NamespaceURI) { Log("Error", "Firma o destino ambiguo."); continue; }
            try { Verify(xml, targets[0], signs[0], Log); }
            catch (Exception e) when (e is CryptographicException or FormatException or ArgumentException or XmlException or InvalidOperationException or NotSupportedException) { Log("Error", "Firma o certificado no verificable."); }
        }
        var raw = Encoding.Latin1.GetString(buffer.ToArray());
        bool uncertain = raw.Contains("<!") || raw.Contains('\0') || raw.IndexOf("<?", 5, StringComparison.Ordinal) >= 0;
        bool latin = raw.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) && raw.Split("?>", 2)[0].Contains("ISO-8859-1", StringComparison.OrdinalIgnoreCase);
        var nodes = root.Nodes("DD").ToArray();
        var matches = Regex.Matches(raw, @"<DD>.*?</DD>", RegexOptions.Singleline | RegexOptions.NonBacktracking);
        for (int i = 0; i < nodes.Length; i++)
        {
            var dd = nodes[i]; if (dd.Parent?.Name.LocalName != "TED") continue;
            string? number = Identity(dd.Parent.Parent);
            void Log(string level, string msg) => issues.Add(new(level, msg, "TED", number, "FRMT", PathOf(dd.Parent) + "/FRMT", Source: SiiCatalog.Stamp));
            var caf = dd.Cl("CAF");
            var da = caf.Cl("DA"); var key = da.Cl("RSAPK");
            if (dd.Parent.Parent.Many("TED").Length > 1 || dd.Parent.Many("DD").Length != 1 || dd.Parent.Many("FRMT").Length > 1 || dd.Many("CAF").Length != 1 || caf.Many("DA").Length != 1 || caf.Many("FRMA").Length > 1 || da.Many("RSAPK").Length > 1 || key.Many("M").Length > 1 || key.Many("E").Length > 1)
            { Log("Advertencia", "FRMT indeterminado. Estructura TED o CAF ausente o ambigua."); continue; }
            void Authority(string level, string message) => issues.Add(new(level, message, "CAF", number, "FRMA", PathOf(caf) + "/FRMA", Source: SiiCatalog.Stamp, Origin: "Control local"));
            if (dd.Cl("CAF").Read("FRMA") == "" || da == null || da.Read("IDK") == "" || dd.Cl("CAF").Cl("FRMA")?.Attribute("algoritmo")?.Value is not ("SHA1withRSA" or "SHA1withDSA"))
                Authority("Error", "CAF incompleto o algoritmo FRMA no reconocido. Autenticidad indeterminada.");
            else
            {
                try
                {
                    Convert.FromBase64String(caf.Read("FRMA"));
                    Authority("Información", "FRMA presente en Base64. Autenticidad indeterminada sin clave oficial de confianza. Autorización fiscal sin verificar.");
                }
                catch (FormatException) { Authority("Error", "FRMA con Base64 inválido. Autenticidad indeterminada."); }
            }
            if (dd.Parent.Read("FRMT") == "" || key == null || dd.Parent.Cl("FRMT")?.Attribute("algoritmo")?.Value != "SHA1withRSA") { Log("Advertencia", "FRMT o clave pública RSA ausente o incompatible."); continue; }
            if (dd.DescendantsAndSelf().Any(e => e.Name.LocalName == "DD" && e != dd || e.HasElements && e.Nodes().OfType<XText>().Any(t => !string.IsNullOrWhiteSpace(t.Value))) || matches.Count != nodes.Length || uncertain || dd.Descendants().Any(e => e.Name.Namespace != dd.Name.Namespace) || matches[i].Value.Any(c => c > 127) && !raw.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase))
            {
                Log("Advertencia", "Bytes DD no identificables de forma inequívoca."); continue;
            }
            var literal = matches[i].Value;
            if (literal.Any(c => c > 127) && !latin) { Log("Advertencia", "FRMT sin verificar por codificación."); continue; }
            try
            {
                using var rsa = RSA.Create();
                if (key.Read("M").Length > 2048 || key.Read("E").Length > 12) throw new FormatException();
                rsa.ImportParameters(new() { Modulus = Convert.FromBase64String(key.Read("M")), Exponent = Convert.FromBase64String(key.Read("E")) });
                var compact = Regex.Replace(literal, @"(</[a-zA-Z0-9]+>|<(?:DD|CAF|DA|RNG|RSAPK)(?: [^>]*)?>)[ \r\n\t]+(?=<)", "$1");
                var bytes = Encoding.Latin1.GetBytes(compact);
                bool ok = rsa.VerifyData(bytes, Convert.FromBase64String(dd.Parent.Read("FRMT")), HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1);
                Log(ok ? "Información" : "Error", ok ? "Integridad TED verificada con la clave declarada en CAF. No acredita autenticidad del CAF ni autorización fiscal." : "Firma TED no coincide.");
            }
            catch (Exception e) when (e is CryptographicException or FormatException or ArgumentException) { Log("Advertencia", "FRMT o clave pública no interpretable."); }
        }
    }
    sealed class Local(XmlDocument xml, XmlElement target) : SignedXml(xml)
    {
        public override XmlElement? GetIdElement(XmlDocument? document, string idValue) => target.GetAttribute("ID") == idValue ? target : null;
    }
    static void Verify(XmlDocument xml, XmlElement target, XmlElement signature, Action<string, string> log)
    {
        XNamespace ds = SignedXml.XmlDsigNamespaceUrl;
        var s = XElement.Parse(signature.OuterXml);
        var info = s.Element(ds + "SignedInfo"); var refs = s.Descendants(ds + "Reference").ToArray();
        var transforms = s.Descendants(ds + "Transform").ToArray();
        if (s.Name != ds + "Signature" || s.Elements(ds + "SignedInfo").Count() != 1 || refs.Length != 1 || refs[0].Parent != info ||
        (string?)refs[0].Attribute("URI") != "#" + target.GetAttribute("ID") || transforms.Length > 1 || transforms.Any(t => (string?)t.Attribute("Algorithm") != SignedXml.XmlDsigC14NTransformUrl || t.HasElements) ||
        (string?)info?.Element(ds + "CanonicalizationMethod")?.Attribute("Algorithm") != SignedXml.XmlDsigC14NTransformUrl ||
        (string?)info?.Element(ds + "SignatureMethod")?.Attribute("Algorithm") != SignedXml.XmlDsigRSASHA1Url ||
        (string?)refs[0].Element(ds + "DigestMethod")?.Attribute("Algorithm") != SignedXml.XmlDsigSHA1Url || s.Descendants(ds + "Object").Any() || s.Descendants(ds + "RetrievalMethod").Any())
        {
            log("Error", "Referencia externa, destino o perfil XMLDSig no admitido."); return;
        }
        if (s.Descendants(ds + "X509Certificate").ToArray() is not [var data]) { log("Advertencia", "Se requiere un certificado público único."); return; }
        var der = Convert.FromBase64String(data.Value);
        if (X509Certificate2.GetCertContentType(der) != X509ContentType.Cert) throw new FormatException();
        using var cert = X509CertificateLoader.LoadCertificate(der);
        var signed = new Local(xml, target) { Resolver = null! }; signed.LoadXml(signature);
        if (!signed.CheckSignature(cert, true)) { log("Error", "Integridad XMLDSig incorrecta."); return; }
        log("Información", "Integridad XMLDSig verificada. Confianza y revocación sin comprobar.");
        var time = target.ChildNodes.OfType<XmlElement>().FirstOrDefault(n => n.LocalName is "TmstFirma" or "TmstFirmaEnv");
        if (DateTime.TryParseExact(time?.InnerText, "yyyy-MM-ddTHH:mm:ss", null, System.Globalization.DateTimeStyles.None, out var date))
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Santiago");
            if (tz.IsInvalidTime(date) || tz.IsAmbiguousTime(date)) { log("Advertencia", "Hora local incierta."); return; }
            var utc = TimeZoneInfo.ConvertTimeToUtc(date, tz);
            if (utc < cert.NotBefore.ToUniversalTime() || utc > cert.NotAfter.ToUniversalTime()) log("Advertencia", "Fecha declarada fuera de vigencia del certificado.");
            else log("Información", "Certificado vigente a la fecha declarada (Santiago).");
        }
        else log("Información", "Vigencia temporal sin verificar.");
    }
}
