import {
  ArrowRight,
  ChevronRight,
  FlaskConical,
  FileSearch,
  GitCompareArrows,
} from "lucide-react";
import Art from "../components/Art";
const cases = [
  [
    "py",
    "Paraguay",
    "SIFEN",
    "Factura y nota de crédito",
    "py-factura",
    "py-receptor",
  ],
  [
    "ar",
    "Argentina",
    "ARCA",
    "Solicitud y respuesta de CAE",
    "respuesta",
    "solicitud",
  ],
  ["cl", "Chile", "SII", "Factura electrónica DTE", "chile"],
  ["uy", "Uruguay", "DGI", "Comprobante fiscal electrónico", "uruguay"],
  ["ar", "Argentina", "ARCA", "Lote con autorización parcial", "arca-lote"],
  [
    "ar",
    "Argentina",
    "ARCA",
    "Factura y nota de crédito parcial",
    "arca-factura",
    "arca-nota",
  ],
  ["ar", "Argentina", "ARCA", "Nota MiPyME con inconsistencias", "arca-fce"],
  ["py", "Paraguay", "SIFEN", "CDC e IVA por ítem", "py-iva"],
  [
    "py",
    "Paraguay",
    "SIFEN",
    "Nota parcial y factura",
    "py-parcial",
    "py-factura",
  ],
  ["py", "Paraguay", "SIFEN", "Lote con resultados mixtos", "py-lote"],
  ["cl", "Chile", "SII", "Folio fuera del CAF", "cl-folio"],
  ["cl", "Chile", "SII", "Nota y factura de Chile", "cl-parcial", "cl-factura"],
  ["cl", "Chile", "SII", "Exportación a pesos", "cl-exportacion"],
  [
    "uy",
    "Uruguay",
    "DGI",
    "Factura y nota parcial de Uruguay",
    "uy-factura",
    "uy-parcial",
  ],
  ["uy", "Uruguay", "DGI", "Acuse mixto de Uruguay", "uy-mixto-ack"],
  ["uy", "Uruguay", "DGI", "Revisar RUT, CAE e IVA", "uy-errores"],
];
export default function Home({
  go,
}: {
  go: (page: number, files?: string[]) => void;
}) {
  return (
    <>
      <h1>Herramientas de soporte</h1>
      <p>Analiza y compara documentos XML de facturación electrónica.</p>
      <div className="cards grid lg:grid-cols-2 gap-5">
        {["Analizador XML", "Comparador XML"].map((title, i) => (
          <button
            key={title}
            className={"tool t" + i}
            onClick={() => go(i + 1)}
          >
            <Art pair={!!i} />
            <div className="symbol">
              {i ? <GitCompareArrows /> : <FileSearch />}
            </div>
            <h2>{title}</h2>
            <p>
              {i
                ? "Compara dos archivos XML y detecta diferencias entre campos y valores."
                : "Inspecciona un archivo XML, valida su estructura y detecta inconsistencias."}
            </p>
            <strong>
              {i ? "Comparar XML" : "Analizar XML"} <ArrowRight size={17} />
            </strong>
          </button>
        ))}
      </div>
      <div className="flex items-center gap-2 mb-4">
        <FlaskConical size={21} className="text-blue-500" />
        <h3>Casos de prueba</h3>
      </div>
      <section className="examples">
        {cases.map(([code, country, system, title, ...files]) => (
          <button key={title} onClick={() => go(files.length, files)}>
            <span className="flex items-center gap-3">
              <img width="29" src={"/" + code + ".svg"} />
              {country}
            </span>
            <small>{system}</small>
            <span>{title}</span>
            <span className={"tag t" + (files.length - 1)}>
              {files.length === 1 ? (
                <FileSearch size={15} />
              ) : (
                <GitCompareArrows size={15} />
              )}
              {files.length === 1 ? "Análisis" : "Comparación"}
            </span>
            <ChevronRight size={18} />
          </button>
        ))}
      </section>
      <p className="foot">
        Los casos de prueba utilizan archivos XML ficticios.
      </p>
    </>
  );
}
