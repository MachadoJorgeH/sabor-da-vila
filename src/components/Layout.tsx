import { useState } from "react";
import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useTheme } from "../hooks/useTheme";
import { useAuth } from "../context/useAuth";
import { LABEL_ROLE } from "../types/usuario";
import type { RoleUsuario } from "../types/usuario";
import logo from "../assets/logo.png";

interface ItemNav {
  to: string;
  label: string;
}

const NAV_EQUIPE: ItemNav[] = [
  { to: "/pedidos", label: "Pedidos" },
  { to: "/cozinha", label: "Cozinha" },
  { to: "/cardapio", label: "Cardápio" },
  { to: "/estoque", label: "Estoque" },
  { to: "/gastos", label: "Gastos" },
  { to: "/historico", label: "Histórico" },
];

const NAV_ADMIN: ItemNav[] = [
  { to: "/financeiro", label: "Financeiro" },
  { to: "/logs", label: "Logs" },
  { to: "/usuarios", label: "Usuários" },
];

function LinkNav({ item, onNavegar }: { item: ItemNav; onNavegar: () => void }) {
  return (
    <NavLink
      to={item.to}
      onClick={onNavegar}
      className={({ isActive }) =>
        `rounded-md px-3 py-2.5 font-medium transition-colors focus-visible:outline-2 focus-visible:outline-ouro ${
          isActive
            ? "bg-lateral-ativo text-lateral-ativo-texto font-semibold"
            : "text-lateral-texto hover:bg-white/5 hover:text-white"
        }`
      }
    >
      {item.label}
    </NavLink>
  );
}

export default function Layout() {
  const { tema, alternar } = useTheme();
  const navigate = useNavigate();
  const { sair, usuario } = useAuth();
  const [menuAberto, setMenuAberto] = useState(false);
  const ehAdmin = usuario?.role === "admin";

  function handleSair() {
    sair();
    navigate("/");
  }

  function fecharMenu() {
    setMenuAberto(false);
  }

  return (
    <div className="flex h-dvh bg-papel">
      <a
        href="#conteudo-principal"
        className="sr-only focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-50 focus:rounded-md focus:bg-ouro focus:px-4 focus:py-2 focus:font-semibold focus:text-sobre-ouro"
      >
        Pular para o conteúdo
      </a>

      {menuAberto && (
        <button
          type="button"
          onClick={fecharMenu}
          aria-label="Fechar menu"
          className="fixed inset-0 z-20 bg-black/40 md:hidden"
        />
      )}

      <aside
        className={`fixed inset-y-0 left-0 z-30 fundo-folhas [--opacidade-folhas:0.82] flex w-60 flex-col px-3.5 py-5 text-lateral-texto transition-transform duration-300 md:static md:w-[232px] md:translate-x-0 ${
          menuAberto ? "translate-x-0" : "-translate-x-full"
        }`}
      >
        <div className="-mx-3.5 -mt-5 mb-5 flex justify-center border-b border-white/10 py-5">
          <img src={logo} alt="Sabor da Vila" width={112} height={112} className="h-28 w-28 object-contain" />
        </div>

        <nav className="flex flex-col gap-0.5 overflow-y-auto" aria-label="Principal">
          {NAV_EQUIPE.map((item) => (
            <LinkNav key={item.to} item={item} onNavegar={fecharMenu} />
          ))}

          {ehAdmin && (
            <>
              <span className="mx-3 mt-5 mb-1.5 text-xs text-lateral-grupo">Administração</span>
              {NAV_ADMIN.map((item) => (
                <LinkNav key={item.to} item={item} onNavegar={fecharMenu} />
              ))}
            </>
          )}
        </nav>

        <div className="mt-auto space-y-3 border-t border-white/12 px-3 pt-4 text-[13px]">
          <button
            type="button"
            role="switch"
            aria-checked={tema === "dark"}
            onClick={alternar}
            className="flex w-full items-center justify-between rounded-md py-1 text-left hover:text-white focus-visible:outline-2 focus-visible:outline-ouro"
          >
            <span>Modo escuro</span>
            <span
              aria-hidden
              className={`relative h-5 w-9 rounded-full transition-colors ${tema === "dark" ? "bg-ouro" : "bg-white/20"}`}
            >
              <span
                className={`absolute top-0.5 h-4 w-4 rounded-full bg-white transition-[left] ${tema === "dark" ? "left-[18px]" : "left-0.5"}`}
              />
            </span>
          </button>
          <div className="flex items-end justify-between gap-2">
            <div className="min-w-0">
              <b className="block truncate font-semibold text-white">{usuario?.name}</b>
              {LABEL_ROLE[usuario?.role as RoleUsuario] ?? usuario?.role}
            </div>
            <button
              type="button"
              onClick={handleSair}
              className="underline underline-offset-2 hover:text-white focus-visible:outline-2 focus-visible:outline-ouro rounded"
            >
              Sair
            </button>
          </div>
        </div>
      </aside>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex items-center justify-between bg-verde px-4 py-3 text-white md:hidden">
          <span className="font-display largura-larga text-lg font-extrabold">Sabor da Vila</span>
          <button
            type="button"
            onClick={() => setMenuAberto(true)}
            className="rounded-md border border-white/30 px-3 py-1.5 text-sm focus-visible:outline-2 focus-visible:outline-ouro"
          >
            Menu
          </button>
        </header>

        <main id="conteudo-principal" className="flex-1 overflow-y-auto px-4 py-5 md:px-7 md:py-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
