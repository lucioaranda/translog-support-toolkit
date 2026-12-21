import { useEffect, useState } from "react";
import { BookOpen, Search } from "lucide-react";
import type { CatalogItem } from "../interfaces/report";
import { searchCatalog } from "../services/api";
export function Reference({ source }: { source?: string }) {
  if (!source) return null;
  const [title, url] = source.split(" · https://");
  return (
    <a
      className="info underline"
      rel="noreferrer"
      target="_blank"
      href={"https://" + url}
    >
      {title}
      {url.includes("#page=") && " · pág. " + url.split("#page=")[1]}
    </a>
  );
}
function SearchPanel({
  sifen,
  sii,
  dgi,
}: {
  sifen: boolean;
  sii: boolean;
  dgi: boolean;
}) {
  const [q, set] = useState("");
  const [items, show] = useState<CatalogItem[]>([]);
  const [status, notify] = useState("Buscando…");
  const [limit, more] = useState(10);
  useEffect(() => {
    const controller = new AbortController();
    const timer = setTimeout(async () => {
      try {
        const data = await searchCatalog(q, controller.signal, sifen, sii, dgi);
        if (!controller.signal.aborted) {
          show(data);
          notify(data.length ? "" : "Sin coincidencias");
          more(10);
        }
      } catch {
        if (!controller.signal.aborted) {
          show([]);
          notify("Catálogo no disponible. Verifica la conexión con la API.");
        }
      }
    }, 200);
    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, [q, sifen, sii, dgi]);
  return (
    <section className="catalog">
      <label className="flex gap-3 items-center">
        <Search size={18} />
        <input
          autoFocus
          maxLength={120}
          aria-label={
            dgi
              ? "Buscar código DGI"
              : sii
                ? "Buscar código SII"
                : sifen
                  ? "Buscar código SIFEN"
                  : "Buscar código ARCA"
          }
          placeholder="Código, descripción, categoría o campo XML"
          value={q}
          onChange={(e) => set(e.target.value)}
        />
      </label>
      <small>
        Buscá códigos o descripciones genéricas. Evitá pegar información
        confidencial.{" "}
        {dgi
          ? "Los motivos v19 requieren confirmar remitente y edición. Las anotaciones XSD pueden diferir."
          : sifen
            ? "Compará la fecha de procesamiento con la vigencia de cada revisión."
            : !sii
              ? "Verificá el servicio indicado en cada coincidencia."
              : ""}
      </small>
      <p aria-live="polite">
        {status ||
          items.length +
            (dgi
              ? " entradas · DGI"
              : sii
                ? " entradas · SII"
                : sifen
                  ? " entradas · SIFEN 150"
                  : " entradas · WSFEv1")}
      </p>
      {items.slice(0, limit).map(({ entry: e, guide: g, source }, i) => (
        <details key={q + i} className="finding" open={items.length === 1}>
          <summary>
            <b className={e.level === "Error" ? "bad" : "info"}>
              {e.code} · {e.level}
            </b>{" "}
            · {e.scope} · {e.category}
            <div>{e.description}</div>
          </summary>
          <p>{e.fields}</p>
          <p>Posible causa · {g.cause}</p>
          <p>Recomendación de soporte · {g.recommendation}</p>
          <Reference source={source} />
        </details>
      ))}
      {items.length > limit && (
        <button className="info" onClick={() => more(limit + 10)}>
          Mostrar más
        </button>
      )}
    </section>
  );
}
export default function ArcaCatalog({
  sifen = false,
  sii = false,
  dgi = false,
}: { sifen?: boolean; sii?: boolean; dgi?: boolean } = {}) {
  const [open, set] = useState(false);
  return (
    <>
      <button
        className="catalogButton"
        aria-expanded={open}
        onClick={() => set(!open)}
      >
        <BookOpen size={18} />{" "}
        {open
          ? "Cerrar catálogo"
          : dgi
            ? "Consultar códigos de DGI"
            : sii
              ? "Consultar códigos de SII"
              : sifen
                ? "Consultar códigos de SIFEN"
                : "Consultar códigos de ARCA"}
      </button>
      {open && <SearchPanel dgi={dgi} sii={sii} sifen={sifen} />}
    </>
  );
}
