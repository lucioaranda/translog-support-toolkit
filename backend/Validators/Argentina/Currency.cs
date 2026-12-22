using static ArcaXml;
using System.Globalization;
public static class Currency
{
    public static void Check(ArcaDocument doc)
    {
        var currency = doc.Get("MonId");
        var raw = doc.Get("MonCotiz");
        if (currency == "")
        {
            if (doc.Item.Child("MonCotiz") != null && raw == "") doc.Add("Advertencia", "Estructura", "MonCotiz", "Campo vacío: MonCotiz", kind: Diagnosis.Empty);
            doc.Add("Advertencia", "Moneda", "MonId", "Moneda ausente. Cotización sin verificar.", code: "10037", expected: "Código de moneda", kind: Diagnosis.Field(doc.Item.Child("MonId") != null, currency));
            return;
        }
        var domestic = currency == "PES";
        if (!domestic && doc.Item.Field("CanMisMonExt") == "S" && doc.Item.Child("MonCotiz") == null) return;
        var numeric = decimal.TryParse(raw, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var rate);
        if (!numeric || rate <= 0 || domestic && rate != 1)
            doc.Add("Error", "Moneda", "MonCotiz", domestic ? "Para PES la cotización debe ser 1." : "Cotización ausente o inválida.", domestic ? "10039" : "10038", domestic ? "1" : "Mayor que cero", recommendation: "Revisar MonId, MonCotiz y modalidad de pago en la solicitud WSFEv1.", kind: Diagnosis.Field(doc.Item.Child("MonCotiz") != null, raw, !numeric ? Diagnosis.Format : domestic ? Diagnosis.Conflict : Diagnosis.Invalid));
        else if (rate >= 10000 || raw.Contains('.') && raw.Split('.')[1].Length > 6)
            doc.Add("Advertencia", "Moneda", "MonCotiz", "Revisar precisión de la cotización.", expected: "Hasta cuatro enteros y seis decimales");
        else if (!domestic)
            doc.Add("Información", "Moneda", "MonCotiz", "Cotización oficial sin verificar. Requiere valor ARCA para la fecha.", origin: "Control externo pendiente · 10119", kind: Diagnosis.Review);
    }
}
