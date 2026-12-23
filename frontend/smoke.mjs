import { chromium } from "playwright-core";
import { readFile } from "node:fs/promises";
import assert from "node:assert/strict";
const browser = await chromium.launch({
  executablePath: process.env.CHROME || "/usr/bin/chromium",
  args: ["--no-sandbox"],
});
try {
  const page = await browser.newPage({
    viewport: { width: 1366, height: 900 },
  });
  page.setDefaultTimeout(5000);
  page.on("pageerror", console.error);
  async function technical() {
    const toggle = page.getByRole("button", {
      name: "Advertencias, detalles técnicos y exportación",
    });
    await toggle
      .or(page.getByText("Resumen técnico", { exact: true }))
      .first()
      .waitFor();
    if (await toggle.isVisible()) await toggle.click();
  }
  for (const [index, match] of [
    "2441",
    "Comprobante 101",
    "11900",
    "Uruguay · DGI",
    "Resultado general informado por ARCA · Parcial",
    "Puede ser parcial",
    "Tipo asociado incompatible",
  ].entries()) {
    await page.goto("http://localhost:5173");
    await page.waitForSelector(".examples");
    if (!index) await page.screenshot({ path: "/tmp/home.png" });
    await page.locator(".examples button").nth(index).click();
    await technical();
    await page.getByText(match).first().waitFor();
    if (index === 4)
      await page.getByText("Rechazados por ARCA (1) · 82").waitFor();
    if (index < 2) await page.locator("input[type=checkbox]").first().check();
    const download = page.waitForEvent("download");
    await page.getByText("Exportar CSV").click();
    assert.equal((await download).suggestedFilename(), "translog.csv");
    console.log(match);
  }
  await page.goto("http://localhost:5173");
  await page.getByText("Analizar XML", { exact: true }).click();
  await page.getByText("Consultar códigos de ARCA").click();
  await page
    .getByText(/Evitá pegar información confidencial/)
    .first()
    .waitFor();
  await page.getByLabel("Buscar código ARCA").fill("10243");
  await page.locator(".catalog").getByText("10243 · Error").waitFor();
  await page.getByText("Cerrar catálogo").click();
  await page.context().grantPermissions(["clipboard-read", "clipboard-write"]);
  await page.locator("input[type=file]").setInputFiles({
    name: "event.xml",
    mimeType: "application/xml",
    buffer: Buffer.from(
      "<FECAESolicitarResponse><Token>SECRET</Token><Errors><Err><Code>600</Code><Msg>=1+1</Msg></Err></Errors></FECAESolicitarResponse>",
    ),
  });
  await page.getByText("Analizar XML", { exact: true }).click();
  await technical();
  await page.getByLabel("Gravedad").selectOption("Error");
  const file = page.waitForEvent("download");
  await page.getByText("Exportar CSV").click();
  const csv = await readFile(await (await file).path(), "utf8");
  assert(csv.includes("'=1+1") && !csv.includes("SECRET"));
  await page.getByText("Copiar resumen y errores").click();
  await page.getByText("Copiado", { exact: true }).waitFor();
  const clip = await page.evaluate(() => navigator.clipboard.readText());
  assert(clip.includes("600") && !clip.includes("SECRET"));
  await page.goto("http://localhost:5173");
  await page.setViewportSize({ width: 375, height: 812 });
  await page.getByLabel("Modo oscuro").click();
  await page.reload();
  await page.waitForSelector(".examples");
  assert(
    await page.evaluate(() => document.documentElement.scrollWidth <= 375),
  );
  await page.getByText("Lote con autorización parcial").click();
  await technical();
  await page.locator(".metrics").waitFor();
  assert(
    await page.evaluate(() => document.documentElement.scrollWidth <= 375),
  );
  await page.reload();
  await page.getByText("Analizar XML", { exact: true }).click();
  await page
    .locator("input[type=file]")
    .setInputFiles("public/examples/chile.xml");
  await page.getByText("Analizar XML", { exact: true }).click();
  await technical();
  await page.getByText("11900").first().waitFor();

  await page.goto("http://localhost:5173");
  await page.getByText("Analizar XML", { exact: true }).click();
  await page.getByText("Consultar códigos de SIFEN").click();
  await page.getByLabel("Buscar código SIFEN").fill("2441");
  await page.locator(".catalog").getByText("2441 · Error").waitFor();
  await page.locator(".catalog").getByText(/NT 10/).waitFor();
  await page.getByText("Cerrar catálogo").click();
  await page.locator("input[type=file]").setInputFiles({
    name: "response.xml",
    mimeType: "application/xml",
    buffer: Buffer.from(
      "<rProtDe><CSC>HIDDEN999</CSC><gResProc><dCodRes>2441</dCodRes><dMsgRes>=2+3</dMsgRes></gResProc></rProtDe>",
    ),
  });
  await page.getByText("Analizar XML", { exact: true }).click();
  await technical();
  await page
    .getByText("2441 · Error", { exact: false })
    .or(page.getByText("Error · 2441"))
    .first()
    .waitFor();
  const pyDownload = page.waitForEvent("download");
  await page.getByText("Exportar CSV").click();
  const pyCsv = await readFile(await (await pyDownload).path(), "utf8");
  assert(
    pyCsv.includes("'=2+3") &&
      pyCsv.includes("2441") &&
      !pyCsv.includes("HIDDEN999"),
  );
  await page.getByText("Copiar resumen y errores").click();
  await page.getByText("Copiado", { exact: true }).waitFor();
  const pyClip = await page.evaluate(() => navigator.clipboard.readText());
  assert(pyClip.includes("2441") && !pyClip.includes("HIDDEN999"));
  for (const [title, marker] of [
    ["CDC e IVA por ítem", "Referencia 1911"],
    ["Nota parcial y factura", "Comparación fiscal · SIFEN"],
    ["Lote con resultados mixtos", "Lote concluido"],
    ["Factura y nota de crédito", "2441 · Receptor distinto"],
  ]) {
    await page.goto("http://localhost:5173");
    await page.getByText(title, { exact: true }).first().click();
    await technical();
    await page.getByText(marker).first().waitFor();
    if (title.startsWith("CDC")) {
      await page.getByLabel("Código", { exact: true }).selectOption("1911");
      await page.getByLabel("Ítem", { exact: true }).selectOption("1");
      await page.getByText("Desglose del CDC").waitFor();
      await page.getByText("Productos e impuestos", { exact: false }).waitFor();
    }
    if (title.startsWith("Nota")) {
      await page.getByText("Documentos asociados · 1").waitFor();
      await page
        .getByRole("heading", { name: "Comparación estructural" })
        .waitFor();
      await page.getByText("Esperable", { exact: true }).first().waitFor();
    }
    assert(
      await page.evaluate(() => document.documentElement.scrollWidth <= 375),
      title + " desborda el ancho",
    );
    console.log("SIFEN", title);
  }
  await page.goto("http://localhost:5173");
  await page.getByText("Analizar XML", { exact: true }).click();
  await page.getByText("Consultar códigos de SII").click();
  await page.getByLabel("Buscar código SII").fill("RSC");
  await page.locator(".catalog").getByText("RSC · Error").first().waitFor();
  await page.getByText("Cerrar catálogo").click();
  for (const [file, marker] of [
    ["rut", "dígito verificador incorrecto"],
    ["iva", "IVA · MntNeto"],
    ["folio", "Folio fuera del rango CAF"],
    ["ted", "TED inconsistente"],
    ["compra", "Impuestos y retenciones"],
    ["firma", "perfil XMLDSig"],
    ["resultados", "XSD conforme"],
    ["exportacion", "9000000"],
  ]) {
    await page
      .locator("input[type=file]")
      .setInputFiles("public/examples/cl-" + file + ".xml");
    await page.getByText("Analizar XML", { exact: true }).click();
    await technical();
    await page.getByText(marker).first().waitFor();
    const dl = page.waitForEvent("download");
    await page.getByText("Exportar CSV").click();
    assert(
      (await readFile(await (await dl).path(), "utf8")).includes(
        file === "compra" ? "MontoImp" : marker,
      ),
    );
    await page.getByText("Copiar resumen y errores").click();
    await page.getByText("Copiado", { exact: true }).waitFor();
    assert(
      await page.evaluate(() => document.documentElement.scrollWidth <= 375),
      file,
    );
    console.log("SII", file);
  }
  await page.goto("http://localhost:5173");
  await page.getByText("Nota y factura de Chile", { exact: true }).click();
  await page.getByText("Comparación fiscal · SII").waitFor();
  await page.getByText("Comparación estructural", { exact: true }).waitFor();
  assert(
    await page.evaluate(() => document.documentElement.scrollWidth <= 375),
  );

  await page.goto("http://localhost:5173");
  await page.getByText("Analizar XML", { exact: true }).click();
  await page.getByText("Consultar códigos de DGI").click();
  await page.getByLabel("Buscar código DGI").fill("E04");
  await page
    .locator(".catalog")
    .getByText(/Firma electrónica inválida/)
    .first()
    .waitFor();
  await page.getByText("Cerrar catálogo").click();
  for (const [name, marker] of [
    ["errores", "RUT ausente"],
    ["sobre", "Nota de Crédito de e-Factura"],
    ["mixto-ack", "Comprobante Rechazado"],
  ]) {
    await page.goto("http://localhost:5173");
    await page.getByText("Analizar XML", { exact: true }).click();
    await page
      .locator("input[type=file]")
      .setInputFiles("public/examples/uy-" + name + ".xml");
    await page.getByText("Analizar XML", { exact: true }).click();
    await technical();
    await page.getByText(marker).first().waitFor();
    if (name === "errores") {
      await page
        .locator(".signature")
        .getByText(/No verificado/)
        .first()
        .click();
      await page
        .locator(".signature")
        .getByText("Revocación", { exact: true })
        .first()
        .waitFor();
      await page.getByLabel("Categoría").selectOption("CAE");
      await page
        .locator("div.finding")
        .getByText("Número fuera del rango declarado")
        .waitFor();
      const downloading = page.waitForEvent("download");
      await page.getByText("Exportar CSV").click();
      assert(
        (await readFile(await (await downloading).path(), "utf8")).includes(
          "Diferencia en MntIVATasaBasica",
        ),
      );
      await page.getByText("Copiar resumen y errores").click();
      await page.getByText("Copiado", { exact: true }).waitFor();
    }
    assert(
      await page.evaluate(() => document.documentElement.scrollWidth <= 375),
      name,
    );
  }
  await page.goto("http://localhost:5173");
  await page
    .getByText("Factura y nota parcial de Uruguay", { exact: true })
    .click();
  await page.getByText("Comparación fiscal · DGI").waitFor();
  await page.getByText("Vinculado", { exact: true }).first().waitFor();
  console.log("DGI · catálogo, CFE, filtros, acuse, sobre y nota");
  for (const [names, marker] of [
    [["ambiguo"], "Identificación ambigua"],
    [["base"], "reconstruido 200"],
    [["pes"], "Para PES la cotización"],
    [["distrito"], "D221/D222"],
    [["repetido", "intercambio"], "Producto línea 2"],
    [["factura", "nota"], "Asociación incompatible"],
  ]) {
    const action = names.length === 1 ? "Analizar XML" : "Comparar XML";
    await page.goto("http://localhost:5173");
    await page.getByText(action, { exact: true }).click();
    for (const [i, name] of names.entries())
      await page
        .locator("input[type=file]")
        .nth(i)
        .setInputFiles(
          "public/examples/" +
            (name === "factura" ? "arca-" : "fase6b-") +
            name +
            ".xml",
        );
    await page.getByText(action, { exact: true }).click();
    await technical();
    await page.getByText(marker).first().waitFor();
    console.log("6B", marker);
  }
  for (const [prefix, field] of [
    ["arca", "CondicionIVAReceptorId"],
    ["cl", "FchEmis"],
    ["py", "dEst"],
    ["uy", "FchEmis"],
  ]) {
    const xml = await readFile(
      "public/examples/" + prefix + "-factura.xml",
      "utf8",
    );
    await page.goto("http://localhost:5173");
    const analyze = page.getByText("Analizar XML", { exact: true });
    await analyze.click();
    await page.locator("input[type=file]").setInputFiles({
      name: "control.xml",
      mimeType: "application/xml",
      buffer: Buffer.from(
        xml.replace(new RegExp("<" + field + ">[^<]*"), "<" + field + ">abc"),
      ),
    });
    await analyze.click();
    const operational = page.getByRole("region", { name: "Transmisión" });
    await operational
      .getByText("Se detectaron impedimentos para transmitir.")
      .waitFor();
    assert((await operational.innerText()).includes(field));
    assert(
      (await operational.innerText()).includes(
        prefix === "arca" ? "Cliente.VAT_ID" : "Ubicación sin confirmar",
      ),
    );
    assert.equal(await page.locator("pre").count(), 0);
    await technical();
    const findings = page.locator("div.finding");
    const finding = findings
      .filter({ hasText: "Formato inválido" })
      .filter({ hasText: field })
      .first();
    await finding.waitFor();
    const message = await finding.innerText();
    assert(
      message.includes("Encontrado · abc") && message.includes("Acción ·"),
    );
    assert(!message.includes("Campo de BD ·"));
    if (prefix !== "uy")
      assert((await findings.first().innerText()).includes("Error"));
    const downloading = page.waitForEvent("download");
    await page.getByText("Exportar CSV").click();
    const exportText = await readFile(await (await downloading).path(), "utf8");
    assert.equal(
      exportText.trimStart().split("\r\n")[0],
      '"Archivo","Gravedad","Mensaje","Origen","Categoría","Comprobante","Código","Campo","Ruta","Encontrado","Esperado","Descripción","Posible causa","Recomendación","Fuente","CDC","Ítem"',
    );
    assert(
      exportText.includes('"' + field + '"') && exportText.includes('"abc"'),
    );
    console.log("6D", prefix, field);
  }
  await page.goto("http://localhost:5173");
  const submit = page.getByText("Analizar XML", { exact: true });
  await submit.click();
  const input = page.locator("input[type=file]");
  const panel = page.getByRole("region", { name: "Transmisión" });
  const upload = async (name) => {
    await input.setInputFiles("public/examples/" + name + ".xml");
    assert.equal(await panel.count(), 0);
    await submit.click();
    await panel.waitFor();
  };
  await upload("uy-cambio");
  assert((await panel.innerText()).includes("TpoCambio"));
  await panel.getByText("Copiar impedimentos").click();
  await panel.getByText("Impedimentos copiados").waitFor();
  const operational = await page.evaluate(() => navigator.clipboard.readText());
  const downloadBlockers = page.waitForEvent("download");
  await panel.getByText("Exportar impedimentos CSV").click();
  for (const output of [
    operational,
    await readFile(await (await downloadBlockers).path(), "utf8"),
  ]) {
    assert(
      output.includes("TpoCambio") &&
        !output.includes("Firma") &&
        !output.includes("<CFE"),
    );
  }
  await upload("uy-rechazado");
  assert((await panel.innerText()).includes("Rechazos informados"));
  assert.equal(await panel.getByText("Copiar impedimentos").count(), 0);
  await upload("arca-exportacion");
  assert((await panel.innerText()).includes("WSFEXv1"));
  assert((await panel.innerText()).includes("Análisis incompleto"));
  await upload("uy-factura");
  assert((await panel.innerText()).includes("No se detectaron impedimentos"));
  assert(!(await panel.innerText()).includes("Firma"));
  await input.setInputFiles({
    name: "vacio.xml",
    mimeType: "application/xml",
    buffer: Buffer.alloc(0),
  });
  await page.getByRole("alert").waitFor();
  assert(await submit.isDisabled());
  assert.equal(await panel.count(), 0);

  // Retener la primera solicitud mientras se selecciona y procesa otro país.
  const delayed = Promise.withResolvers();
  await page.route("**/api/xml/analyze", (route) => delayed.resolve(route), {
    times: 1,
  });
  await input.setInputFiles("public/examples/uy-errores.xml");
  await submit.click();
  const pending = await delayed.promise;
  const cancelled = page.waitForEvent(
    "requestfailed",
    (req) => req === pending.request(),
  );
  await input.setInputFiles("public/examples/arca-factura.xml");
  await pending.continue();
  await cancelled;
  await submit.click();
  await panel.getByText(/Argentina/).waitFor();
  assert(!(await panel.innerText()).includes("Uruguay"));
  await upload("fase6b-ambiguo");
  await panel.getByText("Análisis incompleto").waitFor();
  console.log("6E · selección, cancelación, país, cotización y advertencias");
} finally {
  await browser.close();
}
