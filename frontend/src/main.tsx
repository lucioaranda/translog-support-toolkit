import { createRoot } from "react-dom/client";
import { useState } from "react";
import {
  Layers,
  House,
  FileSearch,
  GitCompareArrows,
  Calculator,
  FolderCog,
  Landmark,
  Database,
  History,
  Settings,
  Moon,
  Sun,
  Menu,
  ChevronRight,
  ShieldCheck,
  PanelLeft,
} from "lucide-react";
import { useTheme } from "./hooks/useTheme";
import Home from "./pages/Home";
import Tool from "./pages/Tool";
import "@fontsource-variable/inter/index.css";
import "./style.css";
const names = [
  "Inicio",
  "Analizador XML",
  "Comparador XML",
  "Auditor contable",
  "Procesador de archivos",
  "Consultas fiscales y aduaneras",
  "Herramientas SQL",
  "Historial",
  "Configuración",
];
const icons = [
  House,
  FileSearch,
  GitCompareArrows,
  Calculator,
  FolderCog,
  Landmark,
  Database,
  History,
  Settings,
];
function App() {
  const [{ page, files }, set] = useState<{ page: number; files?: string[] }>({
    page: 0,
  });
  const [menu, open] = useState(false);
  const { dark, toggle } = useTheme();
  function go(page: number, files?: string[]) {
    set({ page, files });
    open(false);
    window.scrollTo(0, 0);
  }
  return (
    <div className={menu ? "layout expanded" : "layout"}>
      {menu && (
        <button
          aria-label="Cerrar menú"
          className="overlay"
          onClick={() => open(false)}
        />
      )}
      <aside>
        <button className="brand" onClick={() => go(0)}>
          <b>
            <Layers size={27} />
          </b>
          <span>
            Translog<small>Support Toolkit</small>
          </span>
        </button>
        <nav>
          {icons.map((Icon, i) => (
            <div key={i}>
              {(i === 1 || i === 7) && (
                <label>{i === 1 ? "Herramientas" : "Sistema"}</label>
              )}
              <button
                disabled={i > 2}
                className={page === i ? "active" : ""}
                onClick={() => go(i)}
              >
                <Icon size={19} />
                <span>{names[i]}</span>
                {i > 2 && <small title="Próximamente">Pronto</small>}
              </button>
            </div>
          ))}
        </nav>
        <div className="privacy">
          <ShieldCheck size={20} />
          Sin almacenamiento de archivos
        </div>
      </aside>
      <div className="workspace">
        <header>
          <button aria-label="Menú" onClick={() => open(!menu)}>
            <Menu className="mobile" size={21} />
            <PanelLeft className="desktop" size={19} />
          </button>
          <span className="crumb">Espacio de trabajo</span>
          <ChevronRight className="crumb" size={15} />
          <b>{names[page]}</b>
          <button
            aria-label={dark ? "Modo claro" : "Modo oscuro"}
            className="mode"
            onClick={toggle}
          >
            {dark ? <Sun size={20} /> : <Moon size={20} />}
          </button>
          <span className="avatar">TS</span>
        </header>
        <main>
          {page === 0 ? (
            <Home go={go} />
          ) : (
            <Tool key={page} pair={page === 2} examples={files} />
          )}
        </main>
      </div>
    </div>
  );
}
createRoot(document.getElementById("root")!).render(<App />);
