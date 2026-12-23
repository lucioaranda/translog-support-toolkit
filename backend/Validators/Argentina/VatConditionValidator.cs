using static ArcaXml;
public static class VatConditionValidator
{
    const string Key = "CondicionIVAReceptorId", Category = "Condición de IVA";
    public static void Check(ArcaDocument d)
    {
        var rules = d.Catalog.Vat;
        var raw = d.Get(Key);
        var date = d.Date;
        var type = d.Voucher.Type;
        var doc = Numeric(d.Get("DocTipo"));
        if (d.Get("CbteFch") != "" && date == null) d.Add("Advertencia", "Fecha de emisión", "CbteFch", "Fecha inválida. Revisar la vigencia manualmente.", expected: "AAAAMMDD", kind: Diagnosis.Format);
        if (type?.Group is "A" or "ALEY" or "M" && d.Get("DocTipo") == "")
            d.Add("Advertencia", Category, "DocTipo", "Falta identificar el tipo de documento del receptor.", expected: "80", recommendation: "Completar DocTipo con 80 (CUIT) para la clase indicada.", kind: Diagnosis.Field(d.Item.Child("DocTipo") != null, ""));
        else if (type?.Group is "A" or "ALEY" or "M" && doc != 80)
            d.Add("Error", Category, "DocTipo", "La clase " + type.Group + " requiere identificar al receptor por CUIT.", "10013", "80", kind: Diagnosis.Conflict);
        if (date < rules.Available)
        {
            d.Add("Información", Category, Key, "Fecha anterior a la incorporación del campo en WSFEv1. Sin control de IVA.", origin: "Vigencia");
            return;
        }
        if (raw == "")
        {
            bool transition = date != null && date < rules.Revision;
            var state = d.Item.Child(Key) == null ? "ausente" : "vacío";
            d.Add(transition ? "Advertencia" : "Error", Category, Key, $"Falta la condición de IVA del receptor (campo {state}). " + (date == null ? "Sin fecha, verificar vigencia." : transition ? "Revisar transición normativa y fecha de envío." : "Revisar la configuración fiscal del cliente."), date == null ? null : transition ? "10245" : "10246", string.Join(", ", d.Voucher.Allowed), state, "Revisar la configuración fiscal del cliente y completar el campo antes de enviar.", origin: transition ? "Orientación" : date == null ? "Estructura" : "Regla documentada", kind: Diagnosis.Field(d.Item.Child(Key) != null, raw));
            return;
        }
        int id = Numeric(raw);
        if (!raw.All(char.IsAsciiDigit)) d.Add("Error", Category, Key, "El valor no es numérico.", expected: "Entero", recommendation: "Enviar el código numérico de FEParamGetCondicionIvaReceptor.", kind: Diagnosis.Format);
        else if (!rules.Names.ContainsKey(id)) d.Add("Error", Category, Key, "Código inexistente en la tabla de IVA.", "10242", string.Join(", ", rules.Names.Keys));
        else if (type == null) d.Add("Advertencia", Category, "CbteTipo", "Clase desconocida. No se determinó compatibilidad.", recommendation: "Consultar FEParamGetTiposCbte.", kind: Diagnosis.Review);
        else if (!rules.Allowed[type.Group].Contains(id))
            d.Add("Error", Category, Key, $"{id} · {rules.Names[id]} incompatible con {d.Type} · {type.Name}.", "10243", string.Join(", ", d.Voucher.Allowed), kind: Diagnosis.Conflict);
        else if (!(doc == 31 && date >= rules.Funds && id != 15)) d.Add("Correcto", Category, Key, $"Condición compatible con clase {type.Group}.", origin: "Comprobación local");
        if (doc == 31 && date >= rules.Funds)
        {
            if (id != 15) d.Add("Error", Category, Key, "DocTipo 31 está reservado a entidades financieras y requiere IVA No Alcanzado.", "10272", "15", kind: Diagnosis.Conflict);
            if (d.Get("DocNro").Length is 0 or > 4 || Numeric(d.Get("DocNro")) < 0) d.Add("Error", Category, "DocNro", "Número de fondo inválido.", "10271", "Hasta cuatro dígitos");
        }
    }
}
