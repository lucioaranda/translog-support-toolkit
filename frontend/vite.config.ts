import mapping from "../docs/mapping/argentina/field-mapping.json";
import {
  createLogger,
  defineConfig,
  type ViteDevServer,
  type PreviewServer,
} from "vite";
import tailwind from "@tailwindcss/vite";

const logger = createLogger();
logger.error = () =>
  console.error("Vite: error de servidor o de conexión local.");
logger.warn = () => console.warn("Vite: advertencia del servidor local.");
const loopback = ["localhost", "127.0.0.1", "::1"];
function protect(server: ViteDevServer | PreviewServer) {
  server.middlewares.use((req, res, next) => {
    const local = /^(localhost|127\.0\.0\.1|\[::1\])(:\d{1,5})?$/i;
    const origin = req.headers.origin;
    if (
      !local.test(req.headers.host ?? "") ||
      (origin !== undefined &&
        !/^https?:\/\/(localhost|127\.0\.0\.1|\[::1\])(:\d{1,5})?$/i.test(
          origin,
        )) ||
      req.headers["sec-fetch-site"] === "cross-site"
    ) {
      res.writeHead(403).end();
      return;
    }
    next();
  });
}
export default defineConfig(({ command }) => ({
  define: {
    __ARCA_LOCATIONS__: JSON.stringify(
      mapping.mappings
        .filter(
          (m) =>
            m.country === "AR" &&
            m.service === "WSFEv1" &&
            m.evidence === "catalog_verified" &&
            m.entity &&
            m.dbField,
        )
        .map(({ xmlPath, voucherTypes, entity, dbField }) => ({
          xmlPath,
          voucherTypes,
          location: entity + "." + dbField,
        })),
    ),
  },
  customLogger: command === "serve" ? logger : undefined,
  plugins: [
    tailwind(),
    {
      name: "solo-local",
      configResolved(config) {
        if (config.command !== "serve") return;
        for (const options of [config.server, config.preview]) {
          if (
            typeof options.host !== "string" ||
            options.cors !== false ||
            !loopback.includes(options.host)
          )
            throw Error(
              "Solo se admite un servidor local en loopback sin CORS.",
            );
        }
        if (
          process.env.DEBUG ||
          (process.env.VITE_SECURITY_MODE &&
            process.env.VITE_SECURITY_MODE !== "Local")
        )
          throw Error("Use modo Local sin trazas DEBUG.");
      },
      configureServer: protect,
      configurePreviewServer: protect,
    },
  ],
  preview: { host: "localhost", cors: false },
  server: {
    host: "localhost",
    cors: false,
    proxy: { "/api": "http://localhost:5050" },
  },
}));
