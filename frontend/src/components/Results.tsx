import { useState } from "react";
import { csv } from "../services/api";
import type { Result, Report, Row } from "../interfaces/report";
function Source({ report }: { report: Report }) {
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
        <input
          placeholder="Buscar en el XML"
          value={search}
          onChange={(e) => set(e.target.value)}
        />
        <label>
          <input
            type="checkbox"
            checked={only}
            onChange={() => filter(!only)}
          />{" "}
          Solo campos con datos o vacíos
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
}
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
            {visible.slice(0, limit).map((r) => (
              <tr key={r.field}>
                {values(r).map((v, i) => (
                  <td
                    key={i}
                    className={
                      i !== 3
                        ? ""
                        : r.status === "Igual"
                          ? "good"
                          : r.status === "Vacío"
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
  const [copied, set] = useState("");
  const { original, compared, rows } = result;
  const reports = compared ? [original, compared] : [original];
  const issues = reports.flatMap((r, i) =>
    r.issues.map((x) => [i ? "Comparado" : "Original", x.level, x.message]),
  );
  const diff = rows?.filter((r) => r.status !== "Igual") ?? [];
  const errors = issues.filter((x) => x[1] === "Error");
  const summary =
    reports.map((r) => r.country).join(" / ") +
    " · " +
    errors.length +
    " errores · " +
    issues.filter((x) => x[1] === "Advertencia").length +
    " advertencias" +
    (rows ? " · " + diff.length + " diferencias" : "");
  const messages = [
    ...issues.filter((x) => x[1] !== "Información").map((x) => x.join(" · ")),
    ...diff.map((r) => values(r).join(" · ")),
  ];
  return (
    <>
      <h3 className="mt-8">Resumen técnico</h3>
      <p>{summary}</p>
      <div className="actions">
        <button
          onClick={() =>
            csv([
              ["Archivo", "Nivel", "Mensaje"],
              ...issues,
              ...reports.flatMap((r, i) =>
                Object.entries(r.data).map(([k, v]) => [
                  i ? "Comparado" : "Original",
                  k,
                  v,
                ]),
              ),
              ...(rows ? [columns, ...rows.map(values)] : []),
            ])
          }
        >
          Exportar CSV
        </button>
        <button
          onClick={async () => {
            try {
              await navigator.clipboard.writeText(
                [summary, ...messages].join("\n"),
              );
              set("Copiado");
            } catch {
              set("No se pudo copiar");
            }
          }}
        >
          Copiar resumen y errores
        </button>
        {copied}
      </div>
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
      {rows && <Table rows={rows} />}
      {reports.map((r, i) => (
        <div key={i}>
          <h3 className="mt-6">
            {i ? "Comparado" : "Original"} · Vista con credenciales ocultas
          </h3>
          <Source report={r} />
        </div>
      ))}
    </>
  );
}
