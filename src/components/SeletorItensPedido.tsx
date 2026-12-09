import { useState } from "react";
import { CATEGORIAS_CARDAPIO } from "../types/cardapio";
import type { ItemCardapio, CategoriaCardapio } from "../types/cardapio";
import { formatarMoeda } from "../utils/formatCurrency";
import { normalizar } from "../utils/texto";
import Abas from "./ui/Abas";
import Campo from "./ui/Campo";
import Contador from "./ui/Contador";
import { classeCampo } from "./ui/estilos";

type Filtro = CategoriaCardapio | "todos";

interface SeletorItensPedidoProps {
  itens: ItemCardapio[];
  quantidades: Record<string, number>;
  onAlterar: (item: ItemCardapio, delta: number) => void;
}

export default function SeletorItensPedido({ itens, quantidades, onAlterar }: SeletorItensPedidoProps) {
  const [busca, setBusca] = useState("");
  const [categoria, setCategoria] = useState<Filtro>("todos");

  const termo = normalizar(busca);
  const filtrados = itens.filter((item) => {
    if (termo) return normalizar(item.nome).includes(termo);
    return categoria === "todos" || item.categoria === categoria;
  });

  return (
    <div>
      <Campo rotulo="Buscar no cardápio">
        <input
          type="search"
          value={busca}
          onChange={(e) => setBusca(e.target.value)}
          placeholder="Digite o nome do item"
          className={classeCampo}
        />
      </Campo>

      {!termo && (
        <Abas
          rotulo="Categorias do cardápio"
          className="mt-3"
          ativa={categoria}
          onMudar={setCategoria}
          abas={[
            { valor: "todos", rotulo: "Todos" },
            ...CATEGORIAS_CARDAPIO.map((cat) => ({ valor: cat, rotulo: cat })),
          ]}
        />
      )}

      <ul className="mt-1">
        {filtrados.map((item) => {
          const qtd = item.id ? (quantidades[item.id] ?? 0) : 0;
          return (
            <li
              key={item.id}
              className="grid grid-cols-[1fr_auto] items-center gap-2.5 border-b border-linha py-2.5"
            >
              <div className="min-w-0">
                <p className="font-medium">{item.nome}</p>
                <p className="text-[13.5px] text-tinta-suave tabular-nums">{formatarMoeda(item.preco)}</p>
              </div>
              {qtd > 0 ? (
                <Contador
                  nome={item.nome}
                  quantidade={qtd}
                  onMenos={() => onAlterar(item, -1)}
                  onMais={() => onAlterar(item, 1)}
                />
              ) : (
                <button
                  type="button"
                  onClick={() => onAlterar(item, 1)}
                  className="rounded-md bg-verde-claro px-3.5 py-2 text-sm font-semibold text-verde-texto transition-colors hover:brightness-95 focus-visible:outline-2 focus-visible:outline-ouro"
                >
                  Adicionar
                </button>
              )}
            </li>
          );
        })}
      </ul>

      {filtrados.length === 0 && (
        <p className="py-6 text-center text-sm text-tinta-suave">Nenhum item com esse nome.</p>
      )}
    </div>
  );
}
