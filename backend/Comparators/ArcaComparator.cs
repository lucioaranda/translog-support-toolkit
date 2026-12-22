using static ArcaXml;
using System.Globalization;
public static class ArcaComparator
{
    static string Value(ArcaVoucher v, string key) => v.Fields.GetValueOrDefault(key, "");
    static bool Same(string a, string b) => a == b || decimal.TryParse(a, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && decimal.TryParse(b, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var m) && n == m;
    public static void AddRows(Report a, Report b, List<Row> rows)
    {
        if (a.Arca == null || b.Arca == null) return;
        AttachRequestValues(a.Arca, b);
        AttachRequestValues(b.Arca, a);
        Compare(a.Arca, b.Arca, false, rows);
        Compare(b.Arca, a.Arca, true, rows);
    }
    // Only join an unambiguous request and response. A note may reuse an invoice number.
    static void AttachRequestValues(ArcaReport source, Report response)
    {
        var requests = source.Vouchers.Where(v => v.Path.Contains("FECAEDetRequest[")).ToLookup(v => v.Number);
        if (requests.Count == 0) return;
        var answers = response.Arca!.Vouchers.ToLookup(v => v.Number);
        for (int i = 0; i < response.Issues.Count; i++)
        {
            var issue = response.Issues[i];
            if (issue.Kind != Diagnosis.Reported || issue.Number == null || issue.Number.StartsWith("posición") || string.IsNullOrEmpty(issue.Field)) continue;
            var batch = requests[issue.Number];
            var receipts = answers[issue.Number];
            if (batch.Count() != 1 || receipts.Count() != 1) continue;
            var request = batch.First(); var answer = receipts.First();
            if (!answer.Path.Contains("DetResponse[") || new[] { "CbteTipo", "PtoVta", "Cuit", "CbteHasta" }.Any(k => Value(request, k) != "" && Value(answer, k) != "" && !Same(Value(request, k), Value(answer, k)))) continue;
            if (issue.Field.Contains("CbteAsoc") || issue.Field.Contains("PeriodoAsoc")) continue;
            var values = request.Fields.Where(pair => issue.Field.Contains("<" + pair.Key + ">")).Select(pair => pair.Key + "=" + (pair.Value == "" ? "(vacío)" : pair.Value)).ToArray();
            if (values.Length > 0) response.Issues[i] = issue with { Value = string.Join(", ", values) };
        }
    }
    static void Compare(ArcaReport source, ArcaReport target, bool reverse, List<Row> rows)
    {
        var invoices = source.Vouchers.Where(v => v.Type?.Kind == "Factura").ToArray();
        if (source.Vouchers.Count == 0) return;
        foreach (var note in target.Vouchers.Where(v => v.Type?.Kind == "Nota"))
        {
            var links = note.Links.Where(l => l.TypeName != "Período").ToArray();
            if (links.Length == 0)
            {
                rows.Add(new("Nota " + note.Number + " · referencia", null, null, "Revisar", note.Links.Count > 0 ? "Asociación por período. Sin factura individual confirmada." : "Documento sin referencia individual."));
                continue;
            }
            foreach (var link in links)
            {
                string Ref(string key) => link.Fields.GetValueOrDefault(key, "");
                bool Match(ArcaVoucher f) => new[] { ("Tipo", "CbteTipo"), ("PtoVta", "PtoVta"), ("Nro", "CbteDesde") }.All(p => Ref(p.Item1).Length is > 0 and <= 12 && Ref(p.Item1).All(char.IsAsciiDigit) && Value(f, p.Item2).All(char.IsAsciiDigit) && Same(Ref(p.Item1), Value(f, p.Item2)));
                var candidates = invoices.Where(Match).Where(f =>
                {
                    var ids = new[] { Ref("Cuit"), Value(f, "Cuit"), Value(note, "Cuit") }.Where(s => s != "").Distinct();
                    return ids.Count() <= 1 && (Ref("CbteFch") == "" || Value(f, "CbteFch") == "" || Ref("CbteFch") == Value(f, "CbteFch"));
                }).Take(2).ToArray();
                if (candidates.Length != 1)
                {
                    var state = invoices.Length == 0 ? "Documento no relacionado" : candidates.Length > 1 ? "Asociación ambigua" : new[] { "Tipo", "PtoVta", "Nro" }.Any(k => Ref(k) == "") ? "Asociación no verificable" : "Asociación incompatible";
                    rows.Add(new("Nota " + note.Number + " · " + link.Path + " · Asociado/Nro", reverse ? Ref("Nro") : null, reverse ? null : Ref("Nro"), "Revisar", state + ". Revisar tipo, punto de venta, número, emisor y fecha. Sin cotejo fiscal.")); continue;
                }
                var invoice = candidates[0];
                var confirmed = AssociatedDocumentsValidator.ValidCuit(Value(invoice, "Cuit")) && (Ref("Cuit") != "" || Value(note, "Cuit") != "");
                var label = (confirmed ? "Asociación confirmada · " : "Candidato a revisión · emisor sin confirmar · ") + $"Factura {invoice.Number} ↔ nota {note.Number} · {link.Path.Split('/').Last()} · ";
                void Check(string field, string key, string submitted, bool reference = false)
                {
                    string original = Value(invoice, key);
                    if (original == "" && submitted == "") return;
                    bool available = original != "" && submitted != "";
                    bool match = available && Same(original, submitted);
                    bool fce = note.Type!.Fce && Match(invoice) && (key is "Cuit" or "DocTipo" or "DocNro");
                    string detail = match ? "Coincidencia local" : !available ? "Faltan datos para cotejar." : fce ? "Revisar identidad FCE según WSFEv1, códigos 10155 y 10183." : reference ? "Referencia distinta de la factura cargada. Revisar otros documentos vinculados." : key.StartsWith("Imp") ? "Revisar el alcance del ajuste. Puede ser parcial." : "Revisión manual según la operación. La diferencia no implica rechazo.";
                    rows.Add(new(label + field, reverse ? submitted : original, reverse ? original : submitted, match ? "Igual" : available && fce ? "Diferente" : "Revisar", detail));
                }
                foreach (var (field, key) in new[] { ("Tipo", "CbteTipo"), ("PtoVta", "PtoVta"), ("Nro", "CbteDesde"), ("Cuit", "Cuit"), ("CbteFch", "CbteFch") })
                    Check("Asociado/" + field, key, Ref(field), true);
                foreach (var key in new[] { "Cuit", "DocTipo", "DocNro", "CondicionIVAReceptorId", "MonId", "MonCotiz", "ImpTotal", "ImpNeto", "ImpIVA", "ImpTrib", "ImpOpEx", "ImpTotConc" })
                    if (links.Length == 1 || !key.StartsWith("Imp")) Check(key, key, Value(note, key));
            }
        }
    }
}
