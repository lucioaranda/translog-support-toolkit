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
  await page.getByLabel("level").selectOption("Error");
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
  await page.getByText("11900").first().waitFor();
} finally {
  await browser.close();
}
