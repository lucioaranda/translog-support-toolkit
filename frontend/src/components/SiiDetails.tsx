import type { Fields, Report, SiiData } from "../interfaces/report";
export function siiRows(r: Report, i: number) {
  const file = i ? "Comparado" : "Original";
  const cells = (data: Fields) =>
    Object.entries(data).map(([k, v]) => k + "=" + v);
  return r.sii
    ? [
        ...r.sii.results.map((x) => [file, "Resultado", ...cells(x)]),
        ...r.sii.documents.flatMap((d) => [
          [file, d.number, ...cells(d.data)],
          ...[d.items, d.links, d.taxes].flatMap((group, j) =>
            group.map((x) => [
              file,
              d.number,
              ["Producto", "Referencia", "Impuesto"][j],
              ...cells(x),
            ]),
          ),
          ...[d.checks, d.skipped].flatMap((g, j) =>
            g.map((s) => [file, d.number, j ? "Sin verificar" : "Control", s]),
          ),
        ]),
      ]
    : [];
}
function Grid({ rows, title }: { rows: Fields[]; title: string }) {
  const fields = [...new Set(rows.flatMap((x) => Object.keys(x)))];
  if (!rows.length) return null;
  return (
    <>
      <h3 className="mt-4">
        {title} · {rows.length}
      </h3>
      <div className="overflow-auto max-h-80">
        <table>
          <thead>
            <tr>
              {fields.map((k) => (
                <th key={k}>{k}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {rows.map((r, i) => (
              <tr key={i}>
                {fields.map((k) => (
                  <td key={k}>{r[k] ?? "—"}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
export function SiiDetails({ data, label }: { data: SiiData; label: string }) {
  return (
    <section className="min-w-0 break-words">
      <h3>Chile · SII · {label}</h3>
      <p>
        La recepción de un envío no acredita la aceptación tributaria ni
        comercial de cada documento.
      </p>
      <Grid title="Carátulas y respuestas" rows={data.results} />
      {data.documents.map((d, i) => (
        <details className="finding min-w-0" key={i} open={i === 0}>
          <summary>
            <b>
              {d.data.Documento} · {d.number}
            </b>{" "}
            · {d.data.Moneda} {d.data.MntTotal}
          </summary>
          {["Datos fiscales y transporte", "Timbre TED y CAF"].map((t, j) => (
            <div key={j}>
              <h3 className="mt-4">{t}</h3>
              <dl className="grid grid-cols-2 md:grid-cols-4 gap-3 my-4">
                {Object.entries(d.data)
                  .filter(([k, v]) => v && k.startsWith("TED · ") === !!j)
                  .map(([k, v]) => (
                    <div key={k}>
                      <dt>{k}</dt>
                      <dd>{v}</dd>
                    </div>
                  ))}
              </dl>
            </div>
          ))}
          <Grid rows={d.items} title="Detalle de productos" />
          <Grid rows={d.taxes} title="Impuestos y retenciones" />
          <Grid rows={d.links} title="Referencias" />
          {[d.checks, d.skipped].map((g, j) => (
            <details key={j}>
              <summary>
                {j ? "Sin verificar" : "Controles correctos"} · {g.length}
              </summary>
              {g.map((s, k) => (
                <p key={k}>{s}</p>
              ))}
            </details>
          ))}
        </details>
      ))}
    </section>
  );
}
