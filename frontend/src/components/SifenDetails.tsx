import type { Report, SifenData } from "../interfaces/report";
import { useState } from "react";
export function sifenRows(r: Report, i: number) {
  const py = r.sifen;
  if (!py) return [];
  const file = i ? "Comparado" : "Original";
  return [
    ...py.results.map((s) => [
      file,
      s.scope,
      s.code,
      s.outcome,
      s.state,
      s.cdc,
      s.protocol,
      s.date,
      s.message,
    ]),
    ...py.documents.flatMap((d) => [
      [file, d.type, d.number, d.cdc, d.version],
      ...d.parts.map((p) => [
        file,
        d.number,
        "CDC",
        p.field,
        p.actual,
        p.expected,
      ]),
      ...d.checks.map((x) => [file, d.number, "Control", x]),
      ...d.skipped.map((x) => [file, d.number, "No realizado", x]),
      ...d.items.map((x, j) => [
        file,
        d.number,
        "Ítem",
        String(j + 1),
        ...Object.entries(x).map(([k, v]) => k + "=" + v),
      ]),
      ...d.links.map((x) => [
        file,
        d.number,
        "Asociado",
        ...Object.entries(x).map(([k, v]) => k + "=" + v),
      ]),
    ]),
  ];
}
function Values({
  data,
  keys,
}: {
  data: Record<string, string>;
  keys?: string;
}) {
  return (
    <dl className="grid grid-cols-2 md:grid-cols-3 xl:grid-cols-4 gap-3 my-4">
      {(keys?.split(" ") ?? Object.keys(data))
        .filter((k) => k in data)
        .map((k) => (
          <div key={k}>
            <dt>{k}</dt>
            <dd>{data[k] || "(vacío)"}</dd>
          </div>
        ))}
    </dl>
  );
}
function Grid({ headers, rows }: { headers: string[]; rows: string[][] }) {
  const [limit, set] = useState(25);
  return (
    <div className="overflow-auto my-3">
      <table style={{ minWidth: headers.length * 125 }}>
        <thead>
          <tr>
            {headers.map((h) => (
              <th key={h}>{h}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.slice(0, limit).map((r, i) => (
            <tr key={i}>
              {r.map((v, j) => (
                <td key={j}>{v || "—"}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
      {rows.length > limit && (
        <button onClick={() => set(limit + 25)}>Mostrar más</button>
      )}
    </div>
  );
}
const columns =
  "dCodInt dDesProSer cUniMed dCantProSer dPUniProSer dDescItem dDescGloItem dAntPreUniIt dAntGloPreUniIt dTotOpeItem iAfecIVA dPropIVA dTasaIVA dBasGravIVA dBasExe dLiqIVAItem".split(
    " ",
  );
export default function SifenDetails({
  data,
  label,
}: {
  data: SifenData;
  label: string;
}) {
  return (
    <section className="sifen">
      <h3>{label} · SIFEN</h3>
      {data.results.length > 0 && (
        <>
          <h4>Resultados informados · {data.results.length}</h4>
          <Grid
            headers={[
              "Servicio",
              "Código",
              "Resultado",
              "Estado XML",
              "CDC",
              "Protocolo",
              "Procesado",
              "Mensaje",
            ]}
            rows={data.results.map((r) => [
              r.scope,
              r.code,
              r.outcome,
              r.state,
              r.cdc,
              r.protocol,
              r.date,
              r.message,
            ])}
          />
        </>
      )}
      {data.documents.map((d, i) => (
        <details key={i} className="finding" open={i === 0}>
          <summary>
            <b>
              {d.type} · {d.number}
            </b>{" "}
            · Versión {d.version || "sin identificar"}
          </summary>
          <p>CDC · {d.cdc || "sin identificar"}</p>
          <Values
            data={d.fields}
            keys="iTiDE dDesTiDE iTipEmi dNumTim dEst dPunExp dNumDoc dSerieNum dFeIniT dFeEmiDE dFecFirma cMoneOpe dTiCam dTotGralOpe dTotIVA dTotalGs iMotEmi dDesMotEmi iCondOpe iCondCred dCuotas"
          />
          <h4>Emisor y receptor</h4>
          <Values
            data={d.fields}
            keys="dNomEmi dRucEm dDVEmi iTipCont cActEco dNomRec iNatRec dRucRec dDVRec iTipIDRec dNumIDRec cPaisRec"
          />
          <h4>Desglose del CDC</h4>
          {d.parts.length ? (
            <Grid
              headers={[
                "Campo",
                "Segmento CDC",
                "XML normalizado",
                "Coincidencia",
              ]}
              rows={d.parts.map((p) => [
                p.field,
                p.actual,
                p.expected,
                p.actual === p.expected ? "Sí" : "Revisar",
              ])}
            />
          ) : (
            <p>No disponible</p>
          )}
          <h4>Productos e impuestos · {d.items.length}</h4>
          {d.items.length > 0 && (
            <Grid
              headers={["Ítem", ...columns]}
              rows={d.items.map((r, j) => [
                String(j + 1),
                ...columns.map((k) => r[k]),
              ])}
            />
          )}
          <h4>Documentos asociados · {d.links.length}</h4>
          {d.links.map((l, j) => (
            <Values key={j} data={l} />
          ))}
          <h4>Controles locales, firma, QR y XSD</h4>
          {d.checks.map((x, j) => (
            <div key={j} className="good">
              {x}
            </div>
          ))}
          <h4>Validaciones no realizadas</h4>
          {Array.from(new Set(d.skipped)).map((x) => (
            <div key={x}>{x}</div>
          ))}
        </details>
      ))}
    </section>
  );
}
