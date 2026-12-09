import { useState } from "react";
import { UtensilsCrossed } from "lucide-react";
import { useCardapio } from "../hooks/useCardapio";
import { useEhAdmin } from "../context/useAuth";
import { CATEGORIAS_CARDAPIO } from "../types/cardapio";
import type { CategoriaCardapio, ItemCardapio, FotoAcao } from "../types/cardapio";
import { formatarMoeda } from "../utils/formatCurrency";
import { normalizar } from "../utils/texto";
import Modal from "../components/Modal";
import ConfirmarExclusao from "../components/ConfirmarExclusao";
import ItemCardapioForm from "../components/ItemCardapioForm";
import TopoPagina from "../components/ui/TopoPagina";
import Botao from "../components/ui/Botao";
import Abas from "../components/ui/Abas";
import { classeCampo } from "../components/ui/estilos";

type Filtro = CategoriaCardapio | "todos";

export default function Cardapio() {
  const { itens, salvando, adicionar, atualizar, remover } = useCardapio();
  const ehAdmin = useEhAdmin();
  const [criando, setCriando] = useState(false);
  const [itemEditando, setItemEditando] = useState<ItemCardapio | null>(null);
  const [itemExcluindo, setItemExcluindo] = useState<ItemCardapio | null>(null);
  const [busca, setBusca] = useState("");
  const [categoria, setCategoria] = useState<Filtro>("todos");

  async function handleCriar(dados: Omit<ItemCardapio, "id">, foto: FotoAcao) {
    await adicionar(dados, foto);
    setCriando(false);
  }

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

  const termo = normalizar(busca);
  const filtrados = itens.filter((item) => {
    if (termo) return normalizar(item.nome).includes(termo);
    return categoria === "todos" || item.categoria === categoria;
  });

  return (
    <div>
      <TopoPagina titulo="Cardápio" subtitulo={`${itens.length} ${itens.length === 1 ? "item" : "itens"} à venda`}>
        {ehAdmin && (
          <Botao variante="principal" onClick={() => setCriando(true)}>
            Novo item
          </Botao>
        )}
      </TopoPagina>

      <div className="mb-4 rounded-lg border border-linha bg-cartao p-3.5">
        <input
          type="search"
          aria-label="Buscar no cardápio"
          value={busca}
          onChange={(e) => setBusca(e.target.value)}
          placeholder="Buscar pelo nome"
          className={classeCampo}
        />
        {!termo && (
          <Abas
            rotulo="Categorias"
            className="mt-2"
            ativa={categoria}
            onMudar={setCategoria}
            abas={[
              { valor: "todos", rotulo: "Todos" },
              ...CATEGORIAS_CARDAPIO.map((cat) => ({ valor: cat, rotulo: cat })),
            ]}
          />
        )}
      </div>

      <ul className="rounded-lg border border-linha bg-cartao">
        {filtrados.map((item) => (
          <li key={item.id} className="flex flex-wrap items-center gap-x-3 gap-y-1 border-b border-linha px-4 py-3 last:border-b-0">
            <div className="flex h-11 w-11 shrink-0 items-center justify-center overflow-hidden rounded-md bg-papel">
              {item.foto ? (
                <img src={item.foto} alt="" className="h-full w-full object-cover" />
              ) : (
                <UtensilsCrossed size={16} className="text-tinta-suave" />
              )}
            </div>
            <div className="min-w-0 flex-1">
              <p className="font-medium">{item.nome}</p>
              <p className="text-[13px] text-tinta-suave">{item.categoria}</p>
            </div>
            <span className="shrink-0 font-semibold tabular-nums">{formatarMoeda(item.preco)}</span>
            {ehAdmin && (
              <div className="flex w-full justify-end gap-4 sm:w-auto sm:gap-3 sm:pl-1">
                <Botao variante="texto" onClick={() => setItemEditando(item)} aria-label={`Editar ${item.nome}`}>
                  Editar
                </Botao>
                <Botao variante="texto" onClick={() => setItemExcluindo(item)} aria-label={`Excluir ${item.nome}`}>
                  Excluir
                </Botao>
              </div>
            )}
          </li>
        ))}

        {filtrados.length === 0 && (
          <li className="px-4 py-10 text-center text-tinta-suave">
            {itens.length === 0 ? "Nenhum item cadastrado ainda." : "Nenhum item com esse nome."}
          </li>
        )}
      </ul>

      <Modal aberto={criando} onFechar={() => setCriando(false)} titulo="Novo item">
        {criando && <ItemCardapioForm salvando={salvando} onSubmit={handleCriar} />}
      </Modal>

      <Modal aberto={itemEditando !== null} onFechar={() => setItemEditando(null)} titulo="Editar item">
        {itemEditando && (
          <ItemCardapioForm inicial={itemEditando} salvando={salvando} onSubmit={handleSalvarEdicao} />
        )}
      </Modal>

      <ConfirmarExclusao
        aberto={itemExcluindo !== null}
        titulo="Excluir item"
        ocupado={salvando}
        onCancelar={() => setItemExcluindo(null)}
        onConfirmar={handleConfirmarExclusao}
      >
        <p>
          Tirar <b>{itemExcluindo?.nome}</b> do cardápio?
        </p>
      </ConfirmarExclusao>
    </div>
  );
}
