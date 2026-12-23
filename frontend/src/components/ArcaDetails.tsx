import type { Issue, Report } from "../interfaces/report";
import { useState } from "react";
import { Reference } from "./ArcaCatalog";
const labels: Record<string, string> = {
  CbteTipo: "Tipo",
  PtoVta: "Punto de venta",
  Cuit: "CUIT emisor",
  DocTipo: "Tipo de documento",
  DocNro: "Documento receptor",
  CondicionIVAReceptorId: "Condición IVA",
  CbteDesde: "Desde",
  CbteHasta: "Hasta",
  CbteFch: "Emisión",
  MonId: "Moneda",
  MonCotiz: "Tipo de cambio",
  ImpNeto: "Neto",
  ImpIVA: "IVA",
  ImpTrib: "Tributos",
  ImpTotal: "Total",
  CAEFchVto: "Vencimiento del CAE",
  Nro: "Número",
  FchDesde: "Inicio",
  FchHasta: "Fin",
};
const results: Record<string, string> = {
  A: "Aprobado",
  P: "Parcial",
  R: "Rechazado",
};
function Fields({ fields }: { fields: Record<string, string> }) {
  return (
    <dl className="grid grid-cols-2 md:grid-cols-3 xl:grid-cols-4 gap-3 my-4">
      {Object.entries(fields).map(([k, v]) => (
        <div key={k}>
          <dt>{labels[k] || k}</dt>
          <dd>{k === "Resultado" ? results[v] || v : v || "(vacío)"}</dd>
        </div>
      ))}
    </dl>
  );
}
export function outcomes(report: Report) {
  const ar = report.arca;
  if (!ar) return [];
  const rejected = ar.vouchers.filter((v) => v.fields.Resultado === "R");
  const messages = ar.results.map((r) => ({
    text: "Resultado general informado por ARCA · " + (results[r] || r),
    level: r === "R" ? "bad" : r === "P" ? "warn" : "info",
  }));
  if (rejected.length)
    messages.push({
      text:
        "Rechazados por ARCA (" +
        rejected.length +
        ") · " +
        rejected.map((v) => v.number).join(", "),
      level: "bad",
    });
  return messages;
}
export function VoucherList({ report }: { report: Report }) {
  const ar = report.arca!;
  return (
    <section>
      <h3>Comprobantes · Argentina</h3>
      {ar.vouchers.map((v, i) => {
        const local = report.issues.filter((x) =>
          x.path?.startsWith(v.path + "/"),
        );
        const vat = local.filter(
          (x) => x.category === "Condición de IVA" && x.origin !== "ARCA · XML",
        );
        return (
          <details className="finding" key={v.path} open={i === 0}>
            <summary>
              <b>Comprobante {v.number}</b> ·{" "}
              {v.type?.name || "Tipo sin identificar"}{" "}
              {v.fields.Resultado &&
                " · " + (results[v.fields.Resultado] || v.fields.Resultado)}
            </summary>
            <Fields fields={v.fields} />
            <b>Condición de IVA del receptor</b>
            <p>
              {v.vatName || v.fields.CondicionIVAReceptorId || "Sin dato"}{" "}
              {vat.length === 0 && "· Sin comprobación de compatibilidad"}
            </p>
            {vat.map((x, j) => (
              <div key={j} className={color(x.level)}>
                {x.message}
              </div>
            ))}
            {v.allowed.length > 0 && (
              <p>Admitidas por clase · {v.allowed.join(" / ")}</p>
            )}
            <h4 className="mt-4 font-semibold">
              Comprobantes asociados · {v.links.length}
            </h4>
            {v.links.map((link) => (
              <div key={link.path} className="linkDetails">
                <b>{link.typeName || "Referencia"}</b>
                <Fields fields={link.fields} />
                {local
                  .filter((x) => x.path?.startsWith(link.path + "/"))
                  .map((x, j) => (
                    <div key={j} className={color(x.level)}>
                      {x.message} {x.recommendation}
                    </div>
                  ))}
              </div>
            ))}
          </details>
        );
      })}
    </section>
  );
}
function color(level: string) {
  return level === "Error"
    ? "bad"
    : level === "Advertencia"
      ? "warn"
      : level === "Correcto"
        ? "good"
        : "info";
}
export const issueColumns = [
  "Archivo",
  "Gravedad",
  "Mensaje",
  "Origen",
  "Categoría",
  "Comprobante",
  "Código",
  "Campo",
  "Ruta",
  "Encontrado",
  "Esperado",
  "Descripción",
  "Posible causa",
  "Recomendación",
  "Fuente",
  "CDC",
  "Ítem",
];
export function issueValues(x: Issue, i: number) {
  return [
    i ? "Comparado" : "Original",
    x.level,
    x.message,
    x.origin,
    x.category,
    x.number,
    x.code,
    x.field,
    x.path,
    x.value,
    x.expected,
    x.description,
    x.cause,
    x.recommendation,
    x.source,
    x.cdc,
    x.item?.toString(),
  ].map((v) => v ?? "");
}
const kinds: Record<string, string> = {
  required_missing: "Campo obligatorio ausente",
  empty: "Campo vacío",
  invalid_format: "Formato inválido",
  invalid_value: "Valor inválido",
  incompatible_fields: "Campos incompatibles",
  amount_mismatch: "Inconsistencia de importes",
  unverified: "Sin verificar localmente",
  reported: "Informado en el XML",
};
function priority(x: Issue) {
  if (x.severity === "error" || x.level === "Error") return 0;
  if (x.severity === "warning" || x.level === "Advertencia") return 1;
  return 2;
}
export function Diagnostics({ reports }: { reports: Report[] }) {
  const [filters, set] = useState<Record<string, string>>({});
  const [limit, more] = useState(50);
  const all = reports
    .flatMap((r, i) => r.issues.map((x) => ({ x, i })))
    .sort((a, b) => priority(a.x) - priority(b.x));
  const py = reports.some((r) => r.sifen);
  const cl = reports.some((r) => r.sii);
  const uy = reports.some((r) => r.dgi);
  const keys = ["category", "level", "number", "code", "item", "cdc"] as const;
  const visible = all.filter(({ x }) =>
    keys.every((k) => !filters[k] || filters[k] === String(x[k])),
  );
  const counts = ["Error", "Advertencia", "Observación", "Evento", "Correcto"];
  return (
    <>
      <div className="metrics">
        {[
          "Comprobantes",
          "Errores",
          "Advertencias",
          "Observaciones",
          "Eventos",
          "Controles correctos",
        ].map((label, i) => (
          <div key={label}>
            <b className={color(counts[i - 1])}>
              {i
                ? all.filter(({ x }) => x.level === counts[i - 1]).length +
                  (i === 5
                    ? reports.flatMap(
                        (r) =>
                          (r.sii ?? r.sifen)?.documents.flatMap(
                            (d) => d.checks,
                          ) ?? [],
                      ).length
                    : 0)
                : reports.reduce(
                    (n, r) =>
                      n +
                      (r.dgi?.documents.length ??
                        r.arca?.vouchers.length ??
                        (r.sii ?? r.sifen)?.documents.length ??
                        0),
                    0,
                  )}
            </b>
            {label}
          </div>
        ))}
      </div>
      <section>
        <h3>
          Diagnósticos y mensajes de{" "}
          {reports[0].authority ??
            (uy ? "DGI" : cl ? "SII" : py ? "SIFEN" : "ARCA")}
        </h3>
        <p>
          Los controles locales no acreditan autorización. Las observaciones y
          los eventos no implican rechazo.
        </p>
        <div className="actions">
          {keys.slice(0, py ? 6 : cl || uy ? 5 : 3).map((k, i) => (
            <select
              key={k}
              aria-label={
                [
                  "Categoría",
                  "Gravedad",
                  "Comprobante",
                  "Código",
                  "Ítem",
                  "CDC",
                ][i]
              }
              value={filters[k] || ""}
              onChange={(e) => set({ ...filters, [k]: e.target.value })}
            >
              <option value="">
                {
                  [
                    "Todas las categorías",
                    "Todas las gravedades",
                    "Todos los comprobantes",
                    "Todos los códigos",
                    "Todos los ítems",
                    "Todos los CDC",
                  ][i]
                }
              </option>
              {Array.from(
                new Set(all.map(({ x }) => x[k]).filter(Boolean)),
              ).map((v) => (
                <option key={v} value={v}>
                  {v}
                </option>
              ))}
            </select>
          ))}
        </div>
        {!visible.length && "Sin coincidencias"}
        {visible.slice(0, limit).map(({ x, i }, j) => (
          <div className="finding" key={j}>
            <b className={color(x.level)}>
              {x.level}{" "}
              {x.code &&
                (x.origin?.endsWith("· XML") ? " · " : " · Referencia ") +
                  x.code}
            </b>{" "}
            · {i ? "Comparado" : "Original"} · {x.origin || "Estructura"}{" "}
            {x.category && " · " + x.category}
            {x.number &&
              (uy || cl || py || x.origin === "ARCA · XML") &&
              " · Comprobante " + x.number}
            {x.item && " · Ítem " + x.item}
            {x.cdc && <p>CDC · {x.cdc}</p>}
            <div className="my-1 font-medium">{x.message}</div>
            {x.kind && kinds[x.kind] && <p>{kinds[x.kind]}</p>}
            {x.path && <small>{x.path}</small>}
            {(x.field || x.value || x.expected) && (
              <p>
                {[
                  x.field,
                  x.value && "Encontrado · " + x.value,
                  x.expected && "Esperado · " + x.expected,
                ]
                  .filter(Boolean)
                  .join(" · ")}
              </p>
            )}
            {x.description && (
              <details open={x.origin?.endsWith("· XML")}>
                <summary>Detalle del catálogo</summary>
                {x.description}
                {x.cause && <p>Posible causa · {x.cause}</p>}
                <Reference source={x.source} />
              </details>
            )}
            {!x.description && <Reference source={x.source} />}
            {x.recommendation && <p>Acción · {x.recommendation}</p>}
            {x.translogLocation && <p>Translog · {x.translogLocation}</p>}
            {x.databaseField && <p>Campo de BD · {x.databaseField}</p>}
          </div>
        ))}
        {visible.length > limit && (
          <button onClick={() => more(limit + 50)}>Mostrar más</button>
        )}
      </section>
      {reports.map(
        (r, i) =>
          r.arca && (
            <div key={i}>
              {reports.length > 1 && <h3>{i ? "Comparado" : "Original"}</h3>}
              <VoucherList report={r} />
            </div>
          ),
      )}
    </>
  );
}
