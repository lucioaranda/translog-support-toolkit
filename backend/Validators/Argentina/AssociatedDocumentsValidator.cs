using static ArcaXml;
public static class AssociatedDocumentsValidator
{
    const string Category = "Comprobantes asociados";
    public static bool ValidCuit(string s)
    {
        if (s.Length != 11 || !s.All(char.IsAsciiDigit)) return false;
        int sum = s.Zip(new[] { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2, 1 }, (c, w) => (c - '0') * w).Sum();
        return sum % 11 == 0 && sum != 0;
    }
    public static void Check(ArcaDocument d, bool request)
    {
        var rules = d.Catalog.Associations;
        var type = d.Voucher.Type;
        var note = type?.Kind == "Nota";
        var fce = type?.Fce == true;
        var groups = d.Item.Children("CbtesAsoc").ToArray();
        var links = groups.SelectMany(g => g.Children("CbteAsoc")).Concat(d.Item.Children("CbteAsoc")).ToArray();
        var periods = d.Item.Children("PeriodoAsoc").ToArray();

        var cancellation = d.Item.Children("Opcionales").SelectMany(g => g.Children("Opcional")).FirstOrDefault(x => Numeric(x.Field("Id")) == 22).Field("Valor");
        if (request)
        {
            if (groups.Any(g => g.Child("CbteAsoc") == null)) d.Add("Error", Category, "CbtesAsoc", "La lista no contiene CbteAsoc.", "10062");
            if (note && links.Length == 0 && (fce || periods.Length == 0 && !(d.Date < rules.Since)))
                d.Add("Error", Category, "CbtesAsoc", fce ? "La nota MiPyME requiere un comprobante individual." : "La nota requiere comprobante o período asociado.", fce ? "10153" : "10197", fce ? "CbteAsoc" : "CbteAsoc o PeriodoAsoc", kind: Diagnosis.Missing);
            if (periods.Length > 0 && (fce || type?.Kind == "Factura"))
                d.Add("Error", Category, "PeriodoAsoc", "Este tipo no admite período asociado.", fce ? "10196" : "10198");

            if (note && fce && cancellation == "N" && links.Count(x => d.Catalog.Types.GetValueOrDefault(Numeric(x.Field("Tipo"))) is { Kind: "Factura", Fce: true }) != 1)
                d.Add("Error", Category, "CbtesAsoc", "La nota FCE sin anulación requiere una factura.", "10156");
        }
        var seen = new HashSet<(int, int, int)>();
        var group = rules.Groups.FirstOrDefault(g => g.Types.Contains(d.Type));
        int i = 0;
        foreach (var x in links)
        {
            string path = d.Voucher.Path + (x.Parent == d.Item ? "" : "/CbtesAsoc") + $"/CbteAsoc[{++i}]";
            int id = Numeric(x.Field("Tipo")), point = Numeric(x.Field("PtoVta")), number = Numeric(x.Field("Nro"));
            var date = Date(x.Field("CbteFch"));
            d.Voucher.Links.Add(new(path, x.SelectFields("Tipo PtoVta Nro Cuit CbteFch"), d.Catalog.Type(id, date)?.Name));
            if (!request) continue;
            bool valid = true;
            void Fail(string field, string message, string? code, string? expected = null, bool warning = false)
            {
                valid = false;
                d.Add(warning ? "Advertencia" : "Error", Category, field, message, code, expected, x.Field(field), parent: path, origin: warning ? "Orientación" : null, kind: Diagnosis.Field(x.Child(field) != null, x.Field(field), warning ? Diagnosis.Warning : code is "10040" or "10183" ? Diagnosis.Conflict : Diagnosis.Invalid));
            }
            if (id is < 1 or > 999) Fail("Tipo", "Tipo asociado ausente o inválido.", "10057", "1 a 999");
            else if (group != null && !group.Targets.Contains(id))
            {
                if (rules.Special.Contains(id)) Fail("Tipo", "Remito sujeto a reglas especiales. Revisar actividad y régimen.", null, warning: true);
                else Fail("Tipo", "Tipo asociado incompatible con " + d.Type + ".", "10040", string.Join(", ", group.Targets));
            }
            else if (note && fce && cancellation == "S" && rules.Cancellations.TryGetValue(d.Type, out var targets) && !targets.Contains(id))
                Fail("Tipo", "Tipo no admitido para la anulación FCE.", "10183", string.Join(", ", targets));
            else if (note && fce && cancellation == "N" && d.Catalog.Types.GetValueOrDefault(id)?.Kind == "Nota")
                Fail("Tipo", "La nota FCE sin anulación debe referenciar una factura de su clase.", "10157");
            if (point is < 1 or >= 99999) Fail("PtoVta", "Punto de venta asociado ausente o inválido.", "10058", "1 a 99998");
            if (number is < 1 or >= 99999999) Fail("Nro", "Número asociado ausente o inválido.", "10059", "1 a 99999998");
            if (id > 0 && point > 0 && number > 0)
            {
                if (!seen.Add((id, point, number))) Fail("Nro", "Asociación duplicada.", "10060");
                var from = Numeric(d.Get("CbteDesde"));
                if (id == d.Type && point == Numeric(d.Get("PtoVta")) && from > 0 && number >= from && number <= Math.Max(from, Numeric(d.Get("CbteHasta"))) && (x.Field("Cuit") == "" || d.Get("Cuit") == "" || x.Field("Cuit") == d.Get("Cuit")))
                    Fail("Nro", "La referencia apunta al propio comprobante.", "10060");
            }
            var cuit = x.Field("Cuit");
            if (x.Child("Cuit") != null || note && fce)
            {
                if (cuit.Length != 11 || !cuit.All(char.IsAsciiDigit)) Fail("Cuit", "CUIT asociado ausente o mal formado.", "10151", "11 dígitos");
                else if (!ValidCuit(cuit)) Fail("Cuit", "Revisar dígito verificador de CUIT (control técnico módulo 11).", null, warning: true);
                if (fce && cuit != "" && d.Get("Cuit") != "" && cuit != d.Get("Cuit")) Fail("Cuit", "El CUIT asociado difiere del emisor FCE.", "10155", d.Get("Cuit"));
            }
            if (date == null && (x.Child("CbteFch") != null || note && fce))
                Fail("CbteFch", "Fecha asociada ausente o inválida.", x.Field("CbteFch") == "" && note && fce ? "10158" : "10213", "AAAAMMDD");
            if (date > d.Date)
            {
                if (fce && note) Fail("CbteFch", "La fecha asociada supera la de la nota MiPyME.", "10159", d.Get("CbteFch"));
                else if (date!.Value.Month != d.Date!.Value.Month || date.Value.Year != d.Date.Value.Year)
                    Fail("CbteFch", "Fecha posterior de otro mes. Confirmar si el asociado fue autorizado electrónicamente.", "10210", warning: true);
            }
            if (valid && group == null) Fail("Tipo", "No hay matriz verificada para el tipo emisor. Revisar la asociación.", null, warning: true);
            if (valid) d.Add("Correcto", Category, "Nro", "Formato y controles locales de referencia superados.", value: x.Field("Nro"), parent: path, origin: "Comprobación local");
        }
        i = 0;
        foreach (var p in periods)
        {
            var path = d.Voucher.Path + $"/PeriodoAsoc[{++i}]";
            d.Voucher.Links.Add(new(path, p.SelectFields("FchDesde FchHasta"), "Período"));
            if (request) Period(d, p, path, note && !fce);
        }
    }
    static void Period(ArcaDocument d, XElement p, string path, bool allowed)
    {
        bool valid = true;
        void Fail(string field, string code, string message)
        {
            valid = false; d.Add("Error", Category, field, message, code, value: p.Field(field), parent: path);
        }
        var a = Date(p.Field("FchDesde")); var b = Date(p.Field("FchHasta"));
        if (a == null) Fail("FchDesde", p.Field("FchDesde") == "" ? "10199" : "10204", "Inicio ausente o inválido. Usar AAAAMMDD.");
        if (b == null) Fail("FchHasta", p.Field("FchHasta") == "" ? "10203" : "10205", "Fin ausente o inválido. Usar AAAAMMDD.");
        var min = new DateOnly(2006, 1, 1);
        if (a <= min || b <= min) Fail(a <= min ? "FchDesde" : "FchHasta", "10206", "Las fechas deben ser posteriores al 01/01/2006.");
        if (a > b) Fail("FchHasta", "10207", "El período termina antes de comenzar.");
        if (b > d.Date) Fail("FchHasta", "10208", "El período supera la fecha de emisión.");
        if (valid && allowed) d.Add("Correcto", Category, "FchHasta", "Período coherente en el XML.", value: p.Field("FchHasta"), parent: path, origin: "Comprobación local");
    }
}
