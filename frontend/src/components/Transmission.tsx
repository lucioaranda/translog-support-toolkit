import type { Issue, Report } from "../interfaces/report";

declare const __ARCA_LOCATIONS__: {
  xmlPath: string;
  voucherTypes: number[];
  location: string;
}[];

// DGI conserva gravedad de advertencia incluso en requisitos del formato.
const requiredDgi = new Set(
  "RUCEmisor DocRecep RznSoc FmaPago ClauVenta TipoCFE Serie Nro FchEmis CAE_ID DNro HNro FecVenc TpoMoneda TpoCambio Detalle NroLinDet Referencia".split(
    " ",
  ),
);
function blocks(i: Issue) {
  if (i.kind === "reported" || i.kind === "unverified" || i.kind === "warning")
    return false;
  if (i.severity === "error") return true;
  if (i.authority === "ARCA")
    return (
      (i.field === "DocTipo" &&
        i.expected === "80" &&
        (i.kind === "required_missing" || i.kind === "empty")) ||
      (i.field === "MonId" && i.code === "10037") ||
      (i.field === "CbteFch" && i.kind === "invalid_format")
    );
  if (i.authority !== "DGI" || !i.field || !requiredDgi.has(i.field))
    return false;
  if (i.field === "RUCEmisor" || i.field === "DocRecep")
    return i.kind !== "invalid_value";
  return [
    "required_missing",
    "empty",
    "invalid_format",
    "invalid_value",
    "incompatible_fields",
  ].includes(i.kind ?? "");
}
function location(report: Report, i: Issue) {
  if (i.translogLocation) return i.translogLocation;
  if (report.authority === "ARCA" && i.path) {
    const voucher = report.arca?.vouchers.find((v) =>
      i.path?.startsWith(v.path + "/"),
    );
    const path = i.path.replace(/\[\d+\]/g, "");
    const mapping = __ARCA_LOCATIONS__.find(
      (m) =>
        (path === m.xmlPath || path.endsWith("/" + m.xmlPath)) &&
        m.voucherTypes.includes(Number(voucher?.fields.CbteTipo)),
    );
    if (mapping)
      return (
        mapping.location +
        " · referencia de catálogo 7A. Pantalla sin confirmar."
      );
  }
  return "Ubicación sin confirmar. Revisá el origen del dato antes de modificarlo.";
}
export default function Transmission({ report: r }: { report: Report }) {
  const documents =
    r.arca?.vouchers.some((v) => v.path.includes("FECAEDetRequest")) ||
    r.dgi?.documents.length ||
    r.sii?.documents.length ||
    r.sifen?.documents.length;
  const incomplete =
    !documents ||
    !r.authority ||
    r.issues.some((i) => i.field === "TipoDTE" && i.kind === "warning") ||
    r.sifen?.documents.some((d) => d.version !== "150") ||
    r.data["Identificación"]?.includes(" · parcial");
  const groups = new Map<string, Issue[]>();
  for (const i of r.issues) {
    if (!documents || !blocks(i)) continue;
    const key = JSON.stringify([
      i.number,
      i.cdc,
      i.item,
      i.path,
      i.field,
      i.value,
      i.expected,
      i.code,
      i.origin,
      i.field ? null : i.message,
    ]);
    const group = groups.get(key);
    if (group) group.push(i);
    else groups.set(key, [i]);
  }
  return (
    <section className="my-6 break-words" aria-label="Transmisión">
      <h3
        role="status"
        className={groups.size ? "bad" : incomplete ? "warn" : "info"}
      >
        {groups.size
          ? "Se detectaron impedimentos para transmitir."
          : incomplete
            ? "Análisis incompleto"
            : "No se detectaron impedimentos en las validaciones realizadas."}
      </h3>
      <p>
        {r.country} · La validación local no garantiza la aceptación fiscal.
      </p>
      {incomplete && (
        <p>
          Revisá el país y la versión. Cargá el XML completo del comprobante o
          solicitud para verificar la transmisión.
        </p>
      )}
      {Array.from(groups, ([key, group]) => {
        const i = group[0];
        return (
          <article className="finding" key={key}>
            <b>
              {[
                i.number && "Comprobante " + i.number,
                i.item && "Ítem " + i.item,
                i.code,
                i.field || i.category || "Documento",
              ]
                .filter(Boolean)
                .join(" · ")}
            </b>
            {[...new Set(group.map((x) => x.message))].map((m) => (
              <p key={m}>{m}</p>
            ))}
            <p>
              <strong>Translog · </strong>
              {location(r, i)}
            </p>
            <p>
              <strong>Acción · </strong>
              {[
                ...new Set(
                  group.map(
                    (x) =>
                      x.recommendation ||
                      "Corregí el dato indicado y regenerá el XML.",
                  ),
                ),
              ].join(" ")}{" "}
              {i.expected && "Esperado · " + i.expected}
            </p>
            {i.value && <p>Encontrado · {i.value}</p>}
            <small>XML · {i.path || i.field || "Campo sin identificar"}</small>
          </article>
        );
      })}
    </section>
  );
}
