import ArcaCatalog from "../components/ArcaCatalog";
import { useState, useEffect, useRef } from "react";
import { UploadCloud, FileCode2 } from "lucide-react";
import { sample, analyze } from "../services/api";
import type { Result } from "../interfaces/report";
import Results from "../components/Results";
export default function Tool({
  pair,
  examples,
}: {
  pair: boolean;
  examples?: string[];
}) {
  const [files, set] = useState<(File | undefined)[]>(
    pair ? [undefined, undefined] : [undefined],
  );
  const [busy, loading] = useState(false);
  const [error, fail] = useState("");
  const [result, show] = useState<Result>();
  const active = useRef<AbortController | null>(null);
  async function run(data: File[] | Promise<File[]>) {
    active.current?.abort();
    const request = new AbortController();
    active.current = request;
    loading(true);
    fail("");
    show(undefined);
    try {
      const list = await data;
      if (request.signal.aborted) return;
      set(list);
      const output = await analyze(list, request.signal);
      if (!request.signal.aborted) show(output);
    } catch (e) {
      if (!request.signal.aborted)
        fail(
          e instanceof Error &&
            !(
              e instanceof TypeError ||
              e instanceof DOMException ||
              e instanceof SyntaxError
            )
            ? e.message
            : "No se pudo leer o enviar el XML. Volvé a seleccionarlo y revisá la conexión con la API.",
        );
    } finally {
      if (!request.signal.aborted) loading(false);
    }
  }
  useEffect(() => {
    if (examples) run(Promise.all(examples.map(sample)));
    return () => active.current?.abort();
  }, [examples]);
  function choose(list: FileList | null, i: number) {
    if (!list?.length) return;
    active.current?.abort();
    loading(false);
    show(undefined);
    fail("");
    const next = [...files];
    if (list.length === 2 && pair) next.fill(undefined);
    else next[i] = undefined;
    set(next);
    if (list.length > files.length)
      return fail("Demasiados archivos. Seleccioná un XML por posición.");
    const selection = [...next];
    for (const [j, file] of Array.from(list).entries()) {
      if (!/\.xml$/i.test(file.name) || !file.size || file.size > 2097152)
        return fail("Selecciona archivos XML no vacíos de hasta 2 MB.");
      selection[list.length === 2 ? j : i] = file;
    }
    set(selection);
  }
  return (
    <>
      <h1>{pair ? "Comparador" : "Analizador"} XML</h1>
      <p>
        {pair
          ? "Selecciona los dos documentos en el orden que deseas comparar."
          : "Detectá qué datos impiden transmitir el comprobante."}
      </p>
      {!pair && (
        <>
          <ArcaCatalog /> <ArcaCatalog sifen /> <ArcaCatalog sii />{" "}
          <ArcaCatalog dgi />
        </>
      )}
      <div className={"grid gap-4 my-6 " + (pair ? "md:grid-cols-2" : "")}>
        {files.map((file, i) => (
          <label
            key={i}
            className="drop"
            onDragOver={(e) => e.preventDefault()}
            onDrop={(e) => {
              e.preventDefault();
              choose(e.dataTransfer.files, i);
            }}
          >
            {file ? <FileCode2 /> : <UploadCloud />}
            <b>
              {pair
                ? i
                  ? "Archivo comparado"
                  : "Archivo original"
                : "Archivo XML"}
            </b>
            {file?.name || "Arrastra aquí o selecciona un archivo"}
            <small>XML · Máximo 2 MB</small>
            <input
              className="sr-only"
              type="file"
              accept=".xml"
              multiple={pair}
              onChange={(e) => {
                choose(e.target.files, i);
                e.target.value = "";
              }}
            />
          </label>
        ))}
      </div>
      <button
        className="primary"
        disabled={busy || files.includes(undefined)}
        onClick={() => run(files as File[])}
      >
        {busy ? "Procesando…" : pair ? "Comparar XML" : "Analizar XML"}
      </button>
      {error && (
        <p role="alert" className="bad">
          {error}
        </p>
      )}
      {result && <Results result={result} />}
    </>
  );
}
