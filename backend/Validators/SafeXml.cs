using System.Xml;
using System.Text.RegularExpressions;
public static class SafeXml
{
    static readonly Regex Secret = new("token|sign|firma|authorization|clave|pass|secret|credencial|credential|api[_-]?key|access[_-]?key|^auth$|^key$|certif|usuario|username|contraseña|private[_-]?key|security|csc|chashqr|dCarQR|digestvalue|dNumTarj|dCodAuOpe|rsaKey|keyvalue|pfx|pkcs12|codigoSecreto", RegexOptions.IgnoreCase);
    static readonly Regex InlineSecret = new(@"(?i)(?:bearer\s+|(?:csc|cHashQR|IdCSC|token|sign(?:ature)?|firma|clave|password|secret|api[_-]?key|authorization|contraseña)\s*[:=]|-----BEGIN .*PRIVATE KEY-----|<(?:csc|cHashQR|IdCSC|token|sign|password)>)", RegexOptions.NonBacktracking);
    public static XElement Load(IFormFile file)
    {
        if (file.Length is 0 or > 2097152 || !file.FileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Se requiere un XML de hasta 2 MB.");
        try
        {
            using var stream = file.OpenReadStream();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2097152, IgnoreProcessingInstructions = true, IgnoreComments = true });
            var root = XElement.Load(reader, LoadOptions.SetLineInfo);
            if (root.DescendantsAndSelf().Attributes().Any(a => a.Name.LocalName.Length > 128 || (a.IsNamespaceDeclaration && a.Value.Length > 512)))
                throw new InvalidDataException("Nombre o espacio de nombres demasiado largo.");
            int count = 0;
            foreach (var node in root.DescendantsAndSelf())
            {
                if (++count > 12000 || node.Ancestors().Take(49).Count() > 48 || node.Name.LocalName.Length > 128 || (count += node.Attributes().Count()) > 12000)
                    throw new InvalidDataException("El XML supera los límites de complejidad.");
            }
            if (root.Nodes("rDE").Any()) SifenEnvelope.Inspect(root, file);
            foreach (var node in root.DescendantsAndSelf())
            {
                if (node.Name.LocalName.Equals("Auth", StringComparison.OrdinalIgnoreCase) && node.HasElements)
                {
                    node.RemoveAttributes();
                    foreach (var child in node.Elements().Where(c => c.Name.LocalName != "Cuit" || c.HasElements))
                    {
                        child.RemoveAttributes(); child.Value = "[oculto]";
                    }
                    node.Nodes().OfType<XText>().Remove();
                }
                else if ((node.Name.LocalName != "dFecFirma" && Secret.IsMatch(node.Name.LocalName)) || node.Attributes().Any(a => a.Name.LocalName is "name" or "key" && Secret.IsMatch(a.Value)))
                {
                    node.RemoveAttributes(); node.Value = "[oculto]";
                }
                foreach (var attr in node.Attributes().Where(a => !a.IsNamespaceDeclaration && (Secret.IsMatch(a.Name.LocalName) || InlineSecret.IsMatch(a.Value)))) attr.Value = "[oculto]";
            }
            foreach (var text in root.DescendantNodes().OfType<XText>())
                if (InlineSecret.IsMatch(text.Value)) text.Value = "[oculto]";
            return root;
        }
        catch (XmlException e) { throw new InvalidDataException($"XML inválido o DTD prohibida. Línea {e.LineNumber}, posición {e.LinePosition}."); }
        catch (ArgumentException) { throw new InvalidDataException("Codificación XML inválida."); }
    }
}
