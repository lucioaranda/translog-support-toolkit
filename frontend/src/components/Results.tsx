import Transmission from "./Transmission";
import { DgiDetails, dgiRows } from "./DgiDetails";
import { SiiDetails, siiRows } from "./SiiDetails";
import {
  outcomes,
  Diagnostics,
  issueColumns,
  issueValues,
} from "./ArcaDetails";
import SifenDetails, { sifenRows } from "./SifenDetails";
import { memo, useState } from "react";
import { csv } from "../services/api";
import type { Result, Report, Row } from "../interfaces/report";
const Source = memo(function Source({
  report,
  label,
}: {
  report: Report;
  label: string;
}) {
  const [search, set] = useState("");
  const [only, filter] = useState(false);
  const lines = report.xml
    .split("\n")
    .filter(
      (line) =>
        line.toLowerCase().includes(search.toLowerCase()) &&
        (!only || />[^<]+<|\/>|=/.test(line)),
    );
  return (
    <section>
      <h3>{report.country}</h3>
      <dl className="grid sm:grid-cols-2 lg:grid-cols-3 gap-4 my-5">
        {Object.entries(report.data).map(([key, value]) => (
          <div key={key}>
            <dt>{key}</dt>
            <dd>{value}</dd>
          </div>
        ))}
      </dl>
      <div className="actions">
        <label>
          Buscar en el XML {label}
          <input value={search} onChange={(e) => set(e.target.value)} />
        </label>
        <label>
          <input
            type="checkbox"
            checked={only}
            onChange={() => filter(!only)}
          />{" "}
          Solo campos con datos o vacíos · {label}
        </label>
      </div>
      <pre>
        {lines.map((l, i) => (
          <div key={i}>
            {l
              .split(/(<[^>]+>)/g)
              .map((s, j) => (j % 2 ? <span key={j}>{s}</span> : s))}
          </div>
        ))}
        {!lines.length && "Sin resultados"}
      </pre>
    </section>
  );
});
const columns = [
  "Campo XML",
  "Valor original",
  "Valor comparado",
  "Estado",
  "Descripción de la diferencia",
];
function values(r: Row) {
  return [
    r.field,
    r.original ?? "—",
    r.compared ?? "—",
    r.status,
    r.description,
  ];
}
function Table({ rows }: { rows: Row[] }) {
  const [only, set] = useState(false);
  const [limit, more] = useState(100);
  const visible = rows.filter((r) => !only || r.status !== "Igual");
  return (
    <section>
      <label>
        <input type="checkbox" checked={only} onChange={() => set(!only)} />{" "}
        Solo diferencias ({visible.length})
      </label>
      <div className="overflow-auto mt-4">
        <table>
          <thead>
            <tr>
              {columns.map((c) => (
                <th key={c}>{c}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {visible.slice(0, limit).map((r, i) => (
              <tr key={r.field + i}>
                {values(r).map((v, i) => (
                  <td
                    key={i}
                    className={
                      i !== 3
                        ? ""
                        : ["Igual", "Vinculado"].includes(r.status)
                          ? "good"
                          : [
                                "Vacío",
                                "Revisar",
                                "Esperable",
                                "Ambiguo",
                                "Revisión manual",
                                "Diferencia esperable",
                                "Información",
                              ].includes(r.status)
                            ? "warn"
                            : "bad"
                    }
                  >
                    {v === "" ? "(vacío)" : v}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {visible.length > limit && (
        <button onClick={() => more(limit + 100)}>Mostrar más</button>
      )}
    </section>
  );
}
export default function Results({ result }: { result: Result }) {
  const [expanded, toggle] = useState(false);
  if (result.compared) return <Technical result={result} />;
  return (
    <>
      <Transmission report={result.original} />
      <button
        className="catalogButton"
        aria-expanded={expanded}
        onClick={() => toggle(!expanded)}
      >
        Advertencias, detalles técnicos y exportación
      </button>
      {expanded && <Technical result={result} />}
    </>
  );
}
function Technical({ result }: { result: Result }) {
  const [copied, set] = useState("");
  const { original, compared, rows } = result;
  const reports = compared ? [original, compared] : [original];
  const issues = reports.flatMap((r, i) =>
    r.issues.map((x) => issueValues(x, i)),
  );
  const states = reports.flatMap((r, i) =>
    outcomes(r).map((o) => ({ ...o, file: i ? "Comparado" : "Original" })),
  );
  const statusRows = reports.flatMap(
    (r, i) =>
      r.arca?.vouchers
        .filter((v) => v.fields.Resultado)
        .map((v) => [
          i ? "Comparado" : "Original",
          "Resultado",
          v.fields.Resultado,
          "ARCA · XML",
          "Autorización",
          v.number,
        ]) ?? [],
  );
  const fiscal = result.fiscal;
  const details = () =>
    reports.flatMap((r, i) => [
      ...sifenRows(r, i),
      ...siiRows(r, i),
      ...dgiRows(r, i),
    ]);
  const diff = (fiscal ?? rows)?.filter((r) => r.status !== "Igual") ?? [];
  const errors = issues.filter((x) => x[1] === "Error");
  const summary =
    reports.map((r) => r.country).join(" / ") +
    " · " +
    errors.length +
    " errores · " +
    issues.filter((x) => x[1] === "Advertencia").length +
    " advertencias" +
    (rows
      ? " · " +
        diff.filter((r) => r.status !== "Vinculado").length +
        (fiscal ? " diferencias fiscales" : " diferencias")
      : "");
  const messages = () => [
    ...reports.map(
      (r) =>
        r.country + " · " + (r.data["Identificación"] ?? "Sin identificación"),
    ),
    ...states.map((s) => s.file + " · " + s.text),
    ...statusRows.map((x) => x.join(" · ")),
    ...issues.map((x) => x.filter(Boolean).join(" · ")),
    ...details().map((v) => v.join(" · ")),
    ...diff.map((r) => values(r).join(" · ")),
  ];
  return (
    <>
      <h3 className="mt-8">Resumen técnico</h3>
      <p>{summary}</p>
      {states.map((s, i) => (
        <p className={s.level + " break-words"} key={i}>
          {compared && s.file + " · "}
          {s.text}
        </p>
      ))}
      <div className="actions">
        <button
          onClick={() =>
            csv([
              issueColumns,
              ...issues,
              ...states.map((s) => [s.file, "Resultado", s.text]),
              ...statusRows,
              ...reports.flatMap((r, i) =>
                Object.entries(r.data).map(([k, v]) => [
                  i ? "Comparado" : "Original",
                  k,
                  v,
                ]),
              ),
              ...details(),
              ...(fiscal
                ? [["Comparación fiscal"], columns, ...fiscal.map(values)]
                : []),
              ...(rows
                ? [["Comparación estructural"], columns, ...rows.map(values)]
                : []),
            ])
          }
        >
          Exportar CSV
        </button>
        <button
          onClick={async () => {
            try {
              await navigator.clipboard.writeText(
                [summary, ...messages()].join("\n"),
              );
              set("Copiado");
            } catch {
              set("No se pudo copiar");
            }
          }}
        >
          Copiar resumen y errores
        </button>
        <span role="status">{copied}</span>
      </div>
      {reports.some(
        (r) => r.authority || r.arca || r.sifen || r.sii || r.dgi,
      ) ? (
        <Diagnostics reports={reports} />
      ) : (
        <section>
          {issues.map(([name, level, message], i) => (
            <div className="issue" key={i}>
              <b
                className={
                  level === "Error"
                    ? "bad"
                    : level === "Información"
                      ? "info"
                      : "warn"
                }
              >
                {name} · {level}
              </b>{" "}
              {message}
            </div>
          ))}
        </section>
      )}
      {reports.map(
        (r, i) =>
          r.sii && (
            <SiiDetails
              key={i}
              data={r.sii}
              label={i ? "Comparado" : "Original"}
            />
          ),
      )}
      {reports.map((r, i) => (
        <DgiDetails key={i} report={r} i={i} />
      ))}
      {fiscal && (
        <>
          <h3 className="mt-6">
            Comparación fiscal ·{" "}
            {reports[0].authority ??
              (reports[0].dgi ? "DGI" : reports[0].sii ? "SII" : "SIFEN")}
          </h3>
          <p>
            Los metadatos y contenedores se muestran en la comparación
            estructural. Una diferencia esperable requiere revisar el alcance de
            la nota.
          </p>
          <Table rows={fiscal} />
        </>
      )}
      {reports.map(
        (r, i) =>
          r.sifen && (
            <SifenDetails
              key={i}
              data={r.sifen}
              label={compared ? (i ? "Comparado" : "Original") : "Paraguay"}
            />
          ),
      )}
      {rows && (
        <>
          <h3 className="mt-6">Comparación estructural</h3>
          <Table rows={rows} />
        </>
      )}
      {reports.map((r, i) => (
        <div key={i}>
          <h3 className="mt-6">
            {i ? "Comparado" : "Original"} · Vista con credenciales ocultas
          </h3>
          <Source report={r} label={i ? "comparado" : "original"} />
        </div>
      ))}
    </>
  );
}
