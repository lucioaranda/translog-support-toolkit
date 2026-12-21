import type {
  Fields,
  Report,
  DgiSignature,
  SignatureState,
} from "../interfaces/report";
const state: Record<SignatureState, string> = {
  Verificado: "Verificado",
  Invalido: "Inválido",
  NoVerificado: "No verificado",
  NoAplicable: "No aplicable",
  Ausente: "Ausente",
  PerfilNoSoportado: "Perfil no soportado",
  Indeterminado: "Indeterminado",
};
function evidence(s: DgiSignature): Fields {
  return {
    "Firmas directas": String(s.count),
    Estructura: state[s.structure],
    "Referencia a raíz completa": state[s.coverage],
    "Perfil local": state[s.profile],
    Algoritmo: s.algorithm ?? "Sin determinar",
    "Integridad del documento": state[s.documentIntegrity],
    "Integridad de firma": state[s.signatureIntegrity],
    "Vigencia al analizar": state[s.certificateTime],
    Confianza: state[s.trust],
    Revocación: state[s.revocation],
    "Identidad del firmante": state[s.signerIdentity],
    "Autorización fiscal": state[s.authorization],
    Detalle: s.reason,
  };
}
function groups(data: NonNullable<Report["dgi"]>): [string, Fields][] {
  const list: [string, Fields][] = [];
  data.results.forEach((r, i) =>
    list.push([(r.Formato || r.Grupo || "Resumen") + " · " + (i + 1), r]),
  );
  for (const d of data.documents) {
    const label =
      d.fields.Tipo + " · " + (d.identity || "Sin identidad completa");
    list.push([label, d.fields]);
    d.items.forEach((r, i) => list.push([label + " · Línea " + (i + 1), r]));
    d.references.forEach((r, i) =>
      list.push([label + " · Referencia " + (i + 1), r]),
    );
  }
  return list;
}
export function dgiRows(report: Report, i: number) {
  return report.dgi
    ? groups(report.dgi)
        .concat(
          (report.dgi.signatures ?? []).map((s): [string, Fields] => [
            s.document + " · Firma",
            evidence(s),
          ]),
        )
        .flatMap(([label, fields]) =>
          Object.entries(fields).map(([key, value]) => [
            i ? "Comparado" : "Original",
            "DGI",
            label,
            key,
            value,
          ]),
        )
    : [];
}
export function DgiDetails({ report, i }: { report: Report; i: number }) {
  if (!report.dgi) return null;
  return (
    <section className="break-words">
      <h3>Uruguay · {i ? "Comparado" : "Original"}</h3>
      <p>
        Control local. Los estados provienen del XML y no acreditan autorización
        de DGI. El informe puede contener datos personales.
      </p>
      {report.dgi.signatures?.map((s) => (
        <details key={s.document} className="finding signature">
          <summary className={s.signatureIntegrity === "Invalido" ? "bad" : ""}>
            {s.document} · Integridad de firma · {state[s.signatureIntegrity]} ·{" "}
            {s.reason}
          </summary>
          <p>
            La comprobación local no acredita confianza, revocación, identidad
            ni autorización fiscal.
          </p>
          <dl className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-3 my-4">
            {Object.entries(evidence(s)).map(([k, v]) => (
              <div key={k}>
                <dt>{k}</dt>
                <dd>{v}</dd>
              </div>
            ))}
          </dl>
        </details>
      ))}
      {groups(report.dgi).map(([label, fields], index) => (
        <details className="finding" key={index} open={index === 0}>
          <summary>{label}</summary>
          <dl className="grid grid-cols-2 md:grid-cols-4 gap-3 my-4">
            {Object.entries(fields).map(([k, v]) => (
              <div key={k}>
                <dt>{k}</dt>
                <dd>{v}</dd>
              </div>
            ))}
          </dl>
        </details>
      ))}
    </section>
  );
}
