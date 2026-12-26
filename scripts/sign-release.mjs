import assert from "node:assert/strict";
import {
  constants,
  createPrivateKey,
  createPublicKey,
  sign,
  verify,
  createHash,
} from "node:crypto";
import { readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";

const version = process.argv[2];
const dir = join("desktop", "bin", "releases", version);
const publicPem = readFileSync("desktop/updates.pem", "utf8");
assert.ok(publicPem.trim().startsWith("-----BEGIN PUBLIC KEY-----"));
const root = createPublicKey(publicPem);
assert.equal(root.asymmetricKeyType, "rsa");
assert.ok(root.asymmetricKeyDetails.modulusLength >= 3072);
const key = createPrivateKey(process.env.UPDATE_SIGNING_KEY);
assert.ok(
  root.equals(createPublicKey(key)),
  "La firma no corresponde a la raíz instalada",
);
const options = { padding: constants.RSA_PKCS1_PSS_PADDING, saltLength: 32 };
const feed = JSON.parse(readFileSync(join(dir, "releases.win.json")));
assert.equal(feed.Assets.length, 1);
const [asset] = feed.Assets;
assert.equal(asset.Version, version);
assert.equal(asset.FileName, `TranslogSupportToolkit-${version}-full.nupkg`);
const bytes = readFileSync(join(dir, asset.FileName));
assert.equal(bytes.length, asset.Size);
assert.equal(
  createHash("sha256").update(bytes).digest("hex"),
  asset.SHA256.toLowerCase(),
);
for (const file of ["releases.win.json", "SHA256SUMS"]) {
  const path = join(dir, file);
  const data = readFileSync(path);
  const signature = sign("sha256", data, { ...options, key });
  assert.ok(verify("sha256", data, { ...options, key: root }, signature));
  writeFileSync(path + ".sig", signature);
}
