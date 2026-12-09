import { useState } from "react";
import Gaveta from "../Gaveta";
import SeletorItensPedido from "../SeletorItensPedido";
import Botao from "../ui/Botao";
import Campo from "../ui/Campo";
import Contador from "../ui/Contador";
import Segmento from "../ui/Segmento";
import { classeCampo } from "../ui/estilos";
import type { ItemCardapio } from "../../types/cardapio";
import type { ItemPedido, OrigemPedido } from "../../types/pedido";
import { formatarMoeda } from "../../utils/formatCurrency";

interface NovoPedidoProps {
  aberto: boolean;
  onFechar: () => void;
  cardapio: ItemCardapio[];
  salvando: boolean;
  onEnviar: (mesa: string, itens: ItemPedido[], origem: OrigemPedido, observacao: string) => Promise<void>;
}

export default function NovoPedido({ aberto, onFechar, cardapio, salvando, onEnviar }: NovoPedidoProps) {
  const [mesa, setMesa] = useState("");
  const [origem, setOrigem] = useState<OrigemPedido>("salao");
  const [observacao, setObservacao] = useState("");
  const [itens, setItens] = useState<ItemPedido[]>([]);
  const [erro, setErro] = useState("");

  function alterar(item: ItemCardapio, delta: number) {
    const id = item.id;
    if (!id) return;
    setItens((atual) => {
      if (!atual.some((i) => i.cardapioId === id)) {
        return delta > 0
          ? [...atual, { cardapioId: id, nome: item.nome, precoUnitario: item.preco, quantidade: delta }]
          : atual;
      }
      return atual
        .map((i) => (i.cardapioId === id ? { ...i, quantidade: i.quantidade + delta } : i))
        .filter((i) => i.quantidade > 0);
    });
  }


  function alterarNoPedido(cardapioId: string, delta: number) {
    setItens((atual) =>
      atual
        .map((i) => (i.cardapioId === cardapioId ? { ...i, quantidade: i.quantidade + delta } : i))
        .filter((i) => i.quantidade > 0),
    );
  }

  const quantidades = Object.fromEntries(itens.map((i) => [i.cardapioId, i.quantidade]));
  const totalItens = itens.reduce((soma, i) => soma + i.quantidade, 0);
  const total = itens.reduce((soma, i) => soma + i.precoUnitario * i.quantidade, 0);
  const podeEnviar = mesa.trim() !== "" && itens.length > 0 && !salvando;

  async function enviar() {
    if (!podeEnviar) return;
    setErro("");
    try {
      await onEnviar(mesa.trim(), itens, origem, observacao);
      setMesa("");
      setOrigem("salao");
      setObservacao("");
      setItens([]);
      onFechar();
    } catch {
      setErro("Não foi possível enviar o pedido. Confira a internet e tente de novo.");
    }
  }

  return (
    <Gaveta
      aberta={aberto}
      onFechar={onFechar}
      titulo="Novo pedido"
      rodape={
        <>
          {itens.length > 0 && (
            <section aria-label="Itens no pedido" className="mb-3 max-h-40 overflow-y-auto rounded-md border border-linha">
              <h3 className="border-b border-linha px-3 py-2 text-[13.5px] font-semibold">No pedido</h3>
              <ul>
                {itens.map((item) => (
                  <li key={item.cardapioId} className="flex items-center gap-2 border-b border-linha px-3 py-2 last:border-b-0">
                    <span className="min-w-0 flex-1 text-sm">{item.nome}</span>
                    <Contador
                      nome={item.nome}
                      quantidade={item.quantidade}
                      onMenos={() => alterarNoPedido(item.cardapioId, -1)}
                      onMais={() => alterarNoPedido(item.cardapioId, 1)}
                    />
                  </li>
                ))}
              </ul>
            </section>
          )}
          <Campo rotulo="Observação para a cozinha" className="mb-3">
            <input
              value={observacao}
              onChange={(e) => setObservacao(e.target.value)}
              placeholder="Ex.: sem cebola"
              className={classeCampo}
            />
          </Campo>
          {erro && (
            <p role="alert" className="mb-3 rounded-md bg-tomate-claro px-3 py-2 text-sm font-semibold text-tomate-texto">
              {erro}
            </p>
          )}
          <div className="mb-3 flex items-baseline justify-between">
            <span className="text-tinta-suave">
              {totalItens} {totalItens === 1 ? "item" : "itens"}
            </span>
            <b className="font-display text-[22px] font-extrabold tabular-nums">{formatarMoeda(total)}</b>
          </div>
          <Botao variante="principal" cheio onClick={enviar} disabled={!podeEnviar}>
            {salvando ? "Enviando…" : "Enviar para a cozinha"}
          </Botao>
        </>
      }
    >
      <div className="space-y-3.5">
        <Segmento
          rotulo="Onde"
          valor={origem}
          onMudar={setOrigem}
          opcoes={[
            { valor: "salao", rotulo: "Salão" },
            { valor: "app", rotulo: "App / Delivery" },
          ]}
        />

        <Campo rotulo={origem === "app" ? "Código do pedido" : "Mesa ou comanda"}>
          <input
            name="mesa"
            autoComplete="off"
            value={mesa}
            onChange={(e) => setMesa(e.target.value)}
            placeholder={origem === "app" ? "Ex.: iFood 4521" : "Ex.: Mesa 5"}
            className={classeCampo}
          />
        </Campo>

        <SeletorItensPedido itens={cardapio} quantidades={quantidades} onAlterar={alterar} />
      </div>
    </Gaveta>
  );
}
