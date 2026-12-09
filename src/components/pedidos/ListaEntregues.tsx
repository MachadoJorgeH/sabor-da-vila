import { Link } from "react-router-dom";
import Botao from "../ui/Botao";
import { totalPedido } from "../../types/pedido";
import type { Pedido } from "../../types/pedido";
import { formatarHoraISO } from "../../utils/formatDate";
import { formatarMoeda } from "../../utils/formatCurrency";

const LIMITE = 12;

interface ListaEntreguesProps {
  pedidos: Pedido[];
  podeExcluir: boolean;
  onExcluir: (pedido: Pedido) => void;
}

export default function ListaEntregues({ pedidos, podeExcluir, onExcluir }: ListaEntreguesProps) {
  const recentes = [...pedidos].reverse().slice(0, LIMITE);

  return (
    <div className="rounded-lg border border-linha bg-cartao">
      {recentes.length === 0 ? (
        <p className="px-3 py-6 text-center text-sm text-tinta-suave">Nenhum pedido entregue ainda hoje.</p>
      ) : (
        <ul>
          {recentes.map((pedido) => (
            <li
              key={pedido.id}
              className="grid grid-cols-[1fr_auto] items-baseline gap-x-2 border-b border-linha px-3 py-2.5 text-sm"
            >
              <span className="font-semibold">{pedido.mesa}</span>
              <span className="tabular-nums">{formatarMoeda(totalPedido(pedido))}</span>
              <small className="text-[12.5px] text-tinta-suave">
                {formatarHoraISO(pedido.criadoEm)} · {pedido.origem === "app" ? "App" : "Salão"}
              </small>
              {podeExcluir && (
                <Botao
                  variante="texto"
                  onClick={() => onExcluir(pedido)}
                  aria-label={`Excluir o pedido entregue de ${pedido.mesa}`}
                >
                  Excluir
                </Botao>
              )}
            </li>
          ))}
        </ul>
      )}
      <Link
        to="/historico"
        className="block rounded-b-lg px-3 py-2.5 text-[13.5px] font-semibold text-verde-texto hover:underline focus-visible:outline-2 focus-visible:outline-ouro"
      >
        Ver {pedidos.length > LIMITE ? `os ${pedidos.length}` : "todos"} no histórico
      </Link>
    </div>
  );
}
