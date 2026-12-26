import { execFileSync } from "node:child_process";
import {
  existsSync,
  renameSync,
  readFileSync,
  readdirSync,
  writeFileSync,
} from "node:fs";
import { join } from "node:path";
import { createHash } from "node:crypto";
import assert from "node:assert/strict";

const version = process.argv[2];
assert.match(version, /^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$/);
const releases = join("desktop", "bin", "releases", version);
assert.ok(!existsSync(releases));
execFileSync(process.execPath, ["scripts/runtime.mjs", "win-x64", version], {
  stdio: "inherit",
});
const root = join("desktop", "bin", "self-contained", "win-x64");
const dirs = readdirSync(root)
  .map((v) => join(root, v, version))
  .filter(existsSync);
assert.equal(dirs.length, 1);
const id = "TranslogSupportToolkit";
const assembly = readFileSync(join(dirs[0], id + ".dll"));
const testing = process.env.DistributionTest === "true";
assert.equal(assembly.includes("RunProbeAsync"), testing);
if (testing) assert.ok(["0.0.1", "0.0.2"].includes(version));
if (process.env.UpdatePublicKey) {
  const pem = readFileSync(process.env.UpdatePublicKey);
  assert.match(pem.toString(), /^-----BEGIN PUBLIC KEY-----/);
  assert.ok(!pem.includes("PRIVATE KEY"));
  assert.ok(assembly.includes(pem), "Falta la raíz pública en el ejecutable");
} else {
  assert.ok(
    !assembly.includes("updates.pem"),
    "La edición de prueba no debe distribuir claves",
  );
}
execFileSync(
  "vpk",
  [
    ...(process.platform === "win32" ? [] : ["[win]"]),
    "pack",
    "--packId",
    id,
    "--packTitle",
    "Translog Support Toolkit",
    "--packAuthors",
    "Translog",
    "--packVersion",
    version,
    "--packDir",
    dirs[0],
    "--mainExe",
    id + ".exe",
    "--icon",
    "desktop/Toolkit.ico",
    "--runtime",
    "win-x64",
    "--framework",
    "webview2",
    "--releaseNotes",
    "desktop/NOTES.md",
    "--delta",
    "None",
    "--outputDir",
    releases,
    ...(process.env.SIGN_TEMPLATE
      ? ["--signTemplate", process.env.SIGN_TEMPLATE]
      : []),
  ],
  { stdio: "inherit" },
);
renameSync(
  join(releases, id + "-win-Setup.exe"),
  join(releases, id + "-Setup.exe"),
);
const files = [
  id + "-Setup.exe",
  id + "-" + version + "-full.nupkg",
  "releases.win.json",
];
const lines = files.map(
  (name) =>
    createHash("sha256")
      .update(readFileSync(join(releases, name)))
      .digest("hex") +
    "  " +
    name,
);
writeFileSync(join(releases, "SHA256SUMS"), lines.join("\n") + "\n");
