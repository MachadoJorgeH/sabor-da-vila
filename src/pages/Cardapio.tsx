import { useState } from "react";
import { Plus, Pencil, Trash2, UtensilsCrossed } from "lucide-react";
import { useCardapio } from "../hooks/useCardapio";
import type { ItemCardapio, FotoAcao } from "../types/cardapio";
import { formatarMoeda } from "../utils/formatCurrency";
import Modal from "../components/Modal";
import { useEhAdmin } from "../context/useAuth";
import ItemCardapioForm from "../components/ItemCardapioForm";

export default function Cardapio() {
  const { itens, salvando, adicionar, atualizar, remover } = useCardapio();
  const ehAdmin = useEhAdmin();
  const [itemEditando, setItemEditando] = useState<ItemCardapio | null>(null);
  const [itemExcluindo, setItemExcluindo] = useState<ItemCardapio | null>(null);

  async function handleSalvarEdicao(dados: Omit<ItemCardapio, "id">, foto: FotoAcao) {
    if (!itemEditando?.id) return;
    await atualizar(itemEditando.id, dados, foto);
    setItemEditando(null);
  }

  async function handleConfirmarExclusao() {
    if (!itemExcluindo) return;
    await remover(itemExcluindo);
    setItemExcluindo(null);
  }

  const precoMedio = itens.length
    ? itens.reduce((soma, item) => soma + item.preco, 0) / itens.length
    : 0;

  return (
    <div className="space-y-5 md:space-y-8">
      <div className="flex items-end justify-between gap-3">
        <div>
          <span className="font-mono text-[11px] tracking-[0.25em] uppercase text-text-muted">
            Cardápio
          </span>
          <h1 className="font-heading font-semibold text-text text-xl md:text-2xl leading-tight">
            Itens do menu
          </h1>
        </div>
        <div className="text-right shrink-0">
          <span className="block font-mono text-[11px] tracking-[0.15em] uppercase text-text-muted">
            Preço médio
          </span>
          <span className="font-mono text-base md:text-lg font-semibold text-gold">
            {formatarMoeda(precoMedio)}
          </span>
        </div>
      </div>

      {ehAdmin && (
        <div className="bg-card-soft rounded-lg shadow-sm p-4 md:p-6 space-y-4">
          <div className="flex items-center gap-2">
            <div className="w-8 h-8 rounded-full bg-gold-gradient flex items-center justify-center shrink-0">
              <Plus size={16} className="text-gold-contrast" strokeWidth={2.25} />
            </div>
            <span className="font-mono text-[11px] tracking-[0.2em] uppercase text-text-muted">
              Novo item
            </span>
          </div>

          <ItemCardapioForm salvando={salvando} onSubmit={adicionar} />
        </div>
      )}

      <div className="bg-surface border border-border border-t-2 border-t-gold rounded-sm">
        <div className="flex items-center gap-2 px-4 md:px-6 py-4">
          <UtensilsCrossed size={15} className="text-olive" strokeWidth={2} />
          <span className="font-mono text-[11px] tracking-[0.2em] uppercase text-text-muted">
            {itens.length} {itens.length === 1 ? "item" : "itens"} no cardápio
          </span>
        </div>

        <div className="border-t border-dashed border-gold/25" />

        <ul>
          {itens.map((item, idx) => (
            <li key={item.id} className="group relative">
              <span className="absolute left-0 top-0 bottom-0 w-0.5 bg-gold scale-y-0 group-hover:scale-y-100 transition-transform duration-200 ease-out" />
              <div className="flex items-center gap-3 px-4 md:px-6 py-4">
                <div className="w-11 h-11 rounded-md border border-border bg-surface-alt overflow-hidden flex items-center justify-center shrink-0">
                  {item.foto ? (
                    <img src={item.foto} alt="" className="w-full h-full object-cover" />
                  ) : (
                    <UtensilsCrossed size={16} className="text-text-muted" />
                  )}
                </div>
                <div className="flex-1 min-w-0">
                  <p className="font-medium text-text truncate">{item.nome}</p>
                  <span className="inline-block mt-1 font-mono text-[10px] tracking-widest uppercase text-text-muted bg-surface-alt rounded px-1.5 py-0.5">
                    {item.categoria}
                  </span>
                </div>
                <div className="flex items-center gap-3 shrink-0">
                  <span className="font-mono text-sm text-text">{formatarMoeda(item.preco)}</span>
                  {ehAdmin && (
                  <div className="flex items-center gap-1">
                    <button
                      onClick={() => setItemEditando(item)}
                      aria-label={`Editar ${item.nome}`}
                      className="p-3 -m-1 rounded-full text-text-muted hover:text-gold hover:bg-gold/10 transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-gold"
                    >
                      <Pencil size={16} />
                    </button>
                    <button
                      onClick={() => setItemExcluindo(item)}
                      aria-label={`Remover ${item.nome}`}
                      className="p-3 -m-1 rounded-full text-text-muted hover:text-paprika hover:bg-paprika/10 transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-gold"
                    >
                      <Trash2 size={16} />
                    </button>
                  </div>
                  )}
                </div>
              </div>
              {idx < itens.length - 1 && (
                <div className="border-t border-dashed border-gold/25 mx-4 md:mx-6" />
              )}
            </li>
          ))}

          {itens.length === 0 && (
            <li className="px-6 py-12 text-center text-text-muted">
              <UtensilsCrossed size={24} className="mx-auto mb-2" />
              Nenhum item cadastrado ainda
            </li>
          )}
        </ul>
      </div>

      <Modal
        aberto={itemEditando !== null}
        onFechar={() => setItemEditando(null)}
        titulo="Editar item"
      >
        {itemEditando && (
          <ItemCardapioForm
            inicial={itemEditando}
            salvando={salvando}
            onSubmit={handleSalvarEdicao}
          />
        )}
      </Modal>

      <Modal
        aberto={itemExcluindo !== null}
        onFechar={() => setItemExcluindo(null)}
        titulo="Remover item"
      >
        <p className="text-sm text-text">
          Remover <span className="font-semibold">{itemExcluindo?.nome}</span> do cardápio?
        </p>
        <div className="flex justify-end gap-2 mt-5">
          <button
            type="button"
            onClick={() => setItemExcluindo(null)}
            className="px-4 py-2 rounded-md text-sm font-heading text-text-muted hover:text-text hover:bg-surface-alt transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-gold"
          >
            Cancelar
          </button>
          <button
            type="button"
            onClick={handleConfirmarExclusao}
            disabled={salvando}
            className="px-4 py-2 rounded-md text-sm font-heading font-semibold text-white bg-paprika hover:opacity-90 transition-opacity disabled:opacity-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-paprika"
          >
            Remover
          </button>
        </div>
      </Modal>
    </div>
  );
}