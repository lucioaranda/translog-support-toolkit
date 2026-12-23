import type { Result, CatalogItem } from "../interfaces/report";
export async function analyze(
  files: File[],
  signal?: AbortSignal,
): Promise<Result> {
  const body = new FormData();
  files.forEach((file, i) => body.append(i ? "compared" : "original", file));
  const res = await fetch(
    "/api/xml/" + (files.length === 2 ? "compare" : "analyze"),
    { method: "POST", body, signal },
  );
  if (!res.ok)
    throw Error(
      res.status === 400 &&
        res.headers.get("content-type")?.includes("text/plain")
        ? await res.text()
        : "No se pudo procesar la solicitud. Comprueba los archivos y la conexión con la API.",
    );
  const data = await res.json();
  return files.length === 2 ? data : { original: data };
}
export async function sample(name: string) {
  const res = await fetch("/examples/" + name + ".xml");
  if (!res.ok) throw Error("Ejemplo no disponible");
  return new File([await res.blob()], name + ".xml");
}
export function csv(rows: string[][]) {
  const text = rows
    .map((row) =>
      row
        .map(
          (value) =>
            '"' +
            (/^[\s\p{Cc}\p{Cf}]*[=+@＝＋＠－-]/u.test(value) ? "'" : "") +
            value.replaceAll('"', '""') +
            '"',
        )
        .join(","),
    )
    .join("\r\n");
  const a = document.createElement("a");
  a.href = URL.createObjectURL(
    new Blob(["\ufeff", text], { type: "text/csv;charset=utf-8" }),
  );
  a.download = "translog.csv";
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 5000);
}
export async function searchCatalog(
  q: string,
  signal: AbortSignal,
  sifen = false,
  sii = false,
  dgi = false,
): Promise<CatalogItem[]> {
  const res = await fetch(
    "/api/" +
      (dgi ? "dgi" : sii ? "sii" : sifen ? "sifen" : "arca") +
      "/errors?q=" +
      encodeURIComponent(q),
    {
      signal,
    },
  );
  if (!res.ok) throw Error("No se pudo consultar el catálogo.");
  return res.json();
}
