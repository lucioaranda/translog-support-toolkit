import { useState } from "react";
import { csv } from "../services/api";
import type { Issue, Report } from "../interfaces/report";

declare const __ARCA_LOCATIONS__: {
  xmlPath: string;
  voucherTypes: number[];
  location: string;
}[];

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
  const [feedback, setFeedback] = useState("");
  const incomplete = r.analysisIncomplete !== false;
  const rejections = r.issues.filter((i) => i.disposition === "rejection");
  const groups = new Map<string, Issue[]>();
  for (const i of r.issues) {
    if (i.disposition !== "blocker") continue;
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
  function rows() {
    return [
      [
        "Comprobante",
        "Ítem",
        "Código",
        "Problema",
        "Translog",
        "Acción",
        "Campo XML",
        "Esperado",
      ],
      ...Array.from(groups.values(), (group) => {
        const i = group[0];
        return [
          i.number ?? "",
          i.item?.toString() ?? "",
          i.code ?? "",
          [...new Set(group.map((x) => x.message))].join(" · "),
          location(r, i),
          actions(group),
          i.path || i.field || "",
          i.expected ?? "",
        ];
      }),
    ];
  }
  function actions(group: Issue[]) {
    return [
      ...new Set(
        group.map(
          (x) =>
            x.recommendation || "Corregí el dato indicado y regenerá el XML.",
        ),
      ),
    ].join(" ");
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
        {r.country} · {r.service} · La validación local no garantiza la
        aceptación fiscal.
      </p>
      {incomplete && (
        <p>
          {groups.size > 0 && "Análisis incompleto. "}Verificá que sea la
          solicitud completa y que su versión esté cubierta. Consultá los
          controles pendientes en el detalle.
        </p>
      )}
      {rejections.length > 0 && (
        <div className="finding">
          <b>Rechazos informados en el XML</b>
          <p>
            Corresponden a la respuesta recibida. Analizá por separado el XML
            corregido.
          </p>
          {rejections.map((i, n) => (
            <p key={n}>
              {[i.number || i.cdc, i.code, i.message]
                .filter(Boolean)
                .join(" · ")}
            </p>
          ))}
        </div>
      )}
      {groups.size > 0 && (
        <div className="actions">
          <button
            onClick={async () => {
              try {
                await navigator.clipboard.writeText(
                  rows()
                    .map((row) => row.join(" · "))
                    .join("\n"),
                );
                setFeedback("Impedimentos copiados");
              } catch {
                setFeedback("No se pudo copiar. Usá la exportación CSV.");
              }
            }}
          >
            Copiar impedimentos
          </button>
          <button onClick={() => csv(rows())}>Exportar impedimentos CSV</button>
          <span role="status">{feedback}</span>
        </div>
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
              {actions(group)} {i.expected && "Esperado · " + i.expected}
            </p>
            {i.value && <p>Encontrado · {i.value}</p>}
            <small>XML · {i.path || i.field || "Campo sin identificar"}</small>
          </article>
        );
      })}
    </section>
  );
}
