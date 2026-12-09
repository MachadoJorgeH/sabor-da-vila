import { useMemo } from "react";
import { useSearchParams } from "react-router-dom";
import { useHistorico } from "../hooks/useHistorico";
import { LABEL_ORIGEM } from "../types/pedido";
import type { OrigemPedido } from "../types/pedido";
import { diaOperacionalISO } from "../utils/diaOperacional";
import { formatarHoraISO } from "../utils/formatDate";
import { formatarMoeda } from "../utils/formatCurrency";
import { normalizar } from "../utils/texto";
import TopoPagina from "../components/ui/TopoPagina";
import Botao from "../components/ui/Botao";
import Campo from "../components/ui/Campo";
import Segmento from "../components/ui/Segmento";
import { classeCampo } from "../components/ui/estilos";

type FiltroOrigem = "todos" | OrigemPedido;

export default function Historico() {
  const [searchParams, setSearchParams] = useSearchParams();

  const data = searchParams.get("data") ?? diaOperacionalISO();
  const origemParam = searchParams.get("origem");
  const origem: FiltroOrigem = origemParam === "salao" || origemParam === "app" ? origemParam : "todos";
  const busca = searchParams.get("q") ?? "";

  const { vendas, carregando } = useHistorico(data);

  function atualizarFiltro(chave: string, valor: string) {
    const proximos = new URLSearchParams(searchParams);
    if (valor) proximos.set(chave, valor);
    else proximos.delete(chave);
    setSearchParams(proximos);
  }

  const vendasFiltradas = useMemo(() => {
    const termo = normalizar(busca.trim());
    return vendas.filter((venda) => {
      if (origem !== "todos" && (venda.origem ?? "salao") !== origem) return false;
      if (!termo) return true;
      return (
        normalizar(venda.mesa).includes(termo) ||
        venda.itens.some((item) => normalizar(item.nome).includes(termo))
      );
    });
  }, [vendas, origem, busca]);

  const total = vendasFiltradas.reduce((soma, v) => soma + v.total, 0);

  return (
    <div>
      <TopoPagina
        titulo="Histórico"
        subtitulo={`${vendasFiltradas.length} ${vendasFiltradas.length === 1 ? "venda" : "vendas"} · ${formatarMoeda(total)}`}
      />

      <div className="mb-4 space-y-3 rounded-lg border border-linha bg-cartao p-3.5">
        <div className="grid gap-3 sm:grid-cols-[180px_1fr_auto] sm:items-end">
          <Campo rotulo="Dia">
            <input
              type="date"
              value={data}
              onChange={(e) => atualizarFiltro("data", e.target.value)}
              className={classeCampo}
            />
          </Campo>
          <Campo rotulo="Buscar">
            <input
              type="search"
              value={busca}
              onChange={(e) => atualizarFiltro("q", e.target.value)}
              placeholder="Mesa, código do pedido ou item"
              className={classeCampo}
            />
          </Campo>
          <Botao onClick={() => setSearchParams({})}>Limpar</Botao>
        </div>
        <div className="sm:max-w-md">
          <Segmento
            rotulo="Onde"
            valor={origem}
            onMudar={(valor) => atualizarFiltro("origem", valor === "todos" ? "" : valor)}
            opcoes={[
              { valor: "todos", rotulo: "Todos" },
              { valor: "salao", rotulo: "Salão" },
              { valor: "app", rotulo: "App / Delivery" },
            ]}
          />
        </div>
      </div>

      <ul className="rounded-lg border border-linha bg-cartao">
        {vendasFiltradas.map((venda) => {
          const origemVenda = venda.origem ?? "salao";
          return (
            <li key={venda.id} className="grid grid-cols-[52px_1fr_auto] gap-3 border-b border-linha px-4 py-3 last:border-b-0">
              <time className="pt-px font-semibold text-tinta-suave tabular-nums">{formatarHoraISO(venda.criadoEm)}</time>
              <div className="min-w-0">
                <p>
                  <span className="font-semibold">{venda.mesa}</span>
                  <span className={`ml-2 text-[13px] ${origemVenda === "app" ? "font-semibold text-verde-texto" : "text-tinta-suave"}`}>
                    {LABEL_ORIGEM[origemVenda]}
                  </span>
                </p>
                <p className="text-sm text-tinta-suave">
                  {venda.itens.map((item) => `${item.quantidade}× ${item.nome}`).join(", ")}
                </p>
                {venda.observacao && <p className="text-sm text-tomate">Obs.: {venda.observacao}</p>}
              </div>
              <span className="font-semibold tabular-nums">{formatarMoeda(venda.total)}</span>
            </li>
          );
        })}

        {!carregando && vendasFiltradas.length === 0 && (
          <li className="px-4 py-10 text-center text-tinta-suave">Nenhuma venda nesse dia com esses filtros.</li>
        )}
        {carregando && <li className="px-4 py-10 text-center text-tinta-suave">Carregando…</li>}
      </ul>
    </div>
  );
}
