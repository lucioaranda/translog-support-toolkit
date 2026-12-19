import { chromium } from "playwright-core";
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
  ].entries()) {
    await page.goto("http://localhost:5173");
    await page.waitForSelector(".examples");
    if (!index) await page.screenshot({ path: "/tmp/home.png" });
    await page.locator(".examples button").nth(index).click();
    await page.getByText(match).first().waitFor();
    if (index < 2) await page.locator("input[type=checkbox]").first().check();
    const download = page.waitForEvent("download");
    await page.getByText("Exportar CSV").click();
    assert.equal((await download).suggestedFilename(), "translog.csv");
    console.log(match);
  }
  await page.setViewportSize({ width: 375, height: 812 });
  await page.getByLabel("Modo oscuro").click();
  await page.reload();
  await page.waitForSelector(".examples");
  assert(
    await page.evaluate(() => document.documentElement.scrollWidth <= 375),
  );
  await page.getByText("Analizar XML", { exact: true }).click();
  await page
    .locator("input[type=file]")
    .setInputFiles("public/examples/chile.xml");
  await page.getByText("Analizar XML", { exact: true }).click();
  await page.getByText("11900").first().waitFor();
} finally {
  await browser.close();
}
