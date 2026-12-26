// Ejecutar desde la raíz. Sin argumentos verifica la revisión mensual.
import { execFileSync } from "node:child_process";
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";
import assert from "node:assert/strict";

const read = (file) => JSON.parse(readFileSync(file, "utf8"));
const releases = JSON.parse(
  execFileSync(
    "curl",
    [
      "-fsSL",
      "https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json",
    ],
    { maxBuffer: 8 * 1024 * 1024 },
  ),
);
const runtime = releases["latest-runtime"];
assert.match(runtime, /^10\.0\.\d+$/);
assert.ok(["active", "maintenance"].includes(releases["support-phase"]));
assert.equal(
  read("global.json").sdk.version,
  releases["latest-sdk"],
  "Actualizar global.json al último SDK estable de .NET 10 y repetir las regresiones",
);
console.log("SDK", releases["latest-sdk"], "· runtime", runtime);

const rid = process.argv[2];
if (rid) {
  assert.match(rid, /^[a-z0-9]+(?:-[a-z0-9]+)+$/);
  const output = join("backend", "bin", "self-contained", rid, runtime);
  assert.ok(
    !existsSync(output),
    "Mover la publicación anterior antes de regenerar",
  );
  execFileSync(
    "dotnet",
    [
      "publish",
      "backend",
      "-c",
      "Release",
      "-r",
      rid,
      "--self-contained",
      "true",
      "-o",
      output,
    ],
    { stdio: "inherit" },
  );
  const config = read(join(output, "Api.runtimeconfig.json")).runtimeOptions;
  assert.equal(config.tfm, "net10.0");
  for (const name of ["Microsoft.NETCore.App", "Microsoft.AspNetCore.App"]) {
    assert.equal(
      config.includedFrameworks.find((f) => f.name === name)?.version,
      runtime,
    );
  }
  for (const file of [
    "System.Private.CoreLib.dll",
    "Microsoft.AspNetCore.dll",
  ]) {
    assert.ok(existsSync(join(output, file)), file);
  }
  console.log("API autocontenida verificada", output);
}
