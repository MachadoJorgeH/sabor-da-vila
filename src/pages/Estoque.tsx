import { useState } from "react";
import { useEstoque } from "../hooks/useEstoque";
import { useEhAdmin } from "../context/useAuth";
import type { ItemEstoque } from "../types/estoque";
import { formatarMoeda } from "../utils/formatCurrency";
import { normalizar } from "../utils/texto";
import Modal from "../components/Modal";
import ConfirmarExclusao from "../components/ConfirmarExclusao";
import EstoqueForm from "../components/EstoqueForm";
import TopoPagina from "../components/ui/TopoPagina";
import Botao from "../components/ui/Botao";
import { classeCampo } from "../components/ui/estilos";

export default function Estoque() {
  const { itens, salvando, adicionar, remover } = useEstoque();
  const ehAdmin = useEhAdmin();
  const [criando, setCriando] = useState(false);
  const [itemExcluindo, setItemExcluindo] = useState<ItemEstoque | null>(null);
  const [busca, setBusca] = useState("");

  async function handleCriar(dados: Omit<ItemEstoque, "id">) {
    await adicionar(dados);
    setCriando(false);
  }

  async function handleConfirmarExclusao() {
    if (!itemExcluindo) return;
    await remover(itemExcluindo);
    setItemExcluindo(null);
  }

  const totalInvestido = itens.reduce((soma, item) => soma + item.custo, 0);
  const termo = normalizar(busca);
  const filtrados = termo ? itens.filter((item) => normalizar(item.nome).includes(termo)) : itens;

  return (
    <div>
      <TopoPagina
        titulo="Estoque"
        subtitulo={`${itens.length} ${itens.length === 1 ? "item" : "itens"} · ${formatarMoeda(totalInvestido)} investidos`}
      >
        <Botao variante="principal" onClick={() => setCriando(true)}>
          Repor item
        </Botao>
      </TopoPagina>

      <div className="mb-4 rounded-lg border border-linha bg-cartao p-3.5">
        <input
          type="search"
          aria-label="Buscar no estoque"
          value={busca}
          onChange={(e) => setBusca(e.target.value)}
          placeholder="Buscar pelo nome"
          className={classeCampo}
        />
      </div>

      <ul className="rounded-lg border border-linha bg-cartao">
        {filtrados.map((item) => (
          <li key={item.id} className="flex items-center gap-3 border-b border-linha px-4 py-3 last:border-b-0">
            <div className="min-w-0 flex-1">
              <p className="font-medium">{item.nome}</p>
              <p className="text-[13px] text-tinta-suave tabular-nums">
                {item.quantidade} {item.unidade}
              </p>
            </div>
            <span className="shrink-0 font-semibold tabular-nums">{formatarMoeda(item.custo)}</span>
            {ehAdmin && (
              <Botao variante="texto" onClick={() => setItemExcluindo(item)} aria-label={`Excluir ${item.nome}`}>
                Excluir
              </Botao>
            )}
          </li>
        ))}

        {filtrados.length === 0 && (
          <li className="px-4 py-10 text-center text-tinta-suave">
            {busca ? "Nenhum item com esse nome." : "Nenhum item no estoque ainda."}
          </li>
        )}
      </ul>

      <Modal aberto={criando} onFechar={() => setCriando(false)} titulo="Repor item">
        {criando && <EstoqueForm salvando={salvando} onSubmit={handleCriar} />}
      </Modal>

      <ConfirmarExclusao
        aberto={itemExcluindo !== null}
        titulo="Excluir do estoque"
        ocupado={salvando}
        onCancelar={() => setItemExcluindo(null)}
        onConfirmar={handleConfirmarExclusao}
      >
        <p>
          Tirar <b>{itemExcluindo?.nome}</b> do estoque?
        </p>
      </ConfirmarExclusao>
    </div>
  );
}
