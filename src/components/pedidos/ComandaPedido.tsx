import Botao from "../ui/Botao";
import Regua from "../ui/Regua";
import { ACAO_DO_STATUS, LABEL_ORIGEM, totalPedido } from "../../types/pedido";
import type { Pedido } from "../../types/pedido";
import { formatarHoraISO } from "../../utils/formatDate";
import { formatarMoeda } from "../../utils/formatCurrency";
import { MINUTOS_LIMITE, minutosDesde, nivelDoTempo, textoHaQuanto } from "../../utils/tempoPedido";

interface ComandaPedidoProps {
  pedido: Pedido;
  agora: Date;
  podeExcluir: boolean;
  ocupado: boolean;
  onAvancar: () => void;
  onExcluir: () => void;
}

export default function ComandaPedido({
  pedido,
  agora,
  podeExcluir,
  ocupado,
  onAvancar,
  onExcluir,
}: ComandaPedidoProps) {
  const minutos = minutosDesde(pedido.criadoEm, agora);
  const nivel = nivelDoTempo(minutos);
  const acao = ACAO_DO_STATUS[pedido.status];
  const emAndamento = pedido.status === "recebido" || pedido.status === "em_preparo";
  const ehApp = pedido.origem === "app";

  return (
    <article className="rounded-lg border border-linha bg-cartao p-3.5">
      <div className="flex items-start justify-between gap-2">
        <div className="min-w-0">
          <h3 className="font-display largura-estreita text-[30px] font-extrabold leading-[0.95] break-words">
            {pedido.mesa}
          </h3>
          <p className={`mt-1 text-[12.5px] ${ehApp ? "font-semibold text-verde-texto" : "text-tinta-suave"}`}>
            {LABEL_ORIGEM[pedido.origem]}
          </p>
        </div>
        <p className="shrink-0 text-right text-[13px] text-tinta-suave">
          <b className="block text-[15px] font-semibold text-tinta tabular-nums">
            {formatarHoraISO(pedido.criadoEm)}
          </b>
          {textoHaQuanto(minutos)}
        </p>
      </div>

      <ul className="my-2.5 space-y-1">
        {pedido.itens.map((item, i) => (
          <li key={i} className="flex gap-2">
            <span className="min-w-6 font-bold tabular-nums">{item.quantidade}×</span>
            <span>{item.nome}</span>
          </li>
        ))}
      </ul>

      {pedido.observacao && (
        <p className="mb-2.5 rounded-md bg-tomate-claro px-2.5 py-1.5 text-[13.5px] font-semibold text-tomate-texto">
          {pedido.observacao}
        </p>
      )}

      {emAndamento && (
        <div className="mb-3">
          <Regua minutos={minutos} />
          {nivel === "aviso" && (
            <p className="mt-1 text-xs font-semibold text-ambar tabular-nums">
              {Math.floor(minutos)} de {MINUTOS_LIMITE} min
            </p>
          )}
          {nivel === "urgente" && (
            <p className="mt-1 text-xs font-bold text-tomate tabular-nums">
              {Math.floor(minutos)} min, passou do tempo
            </p>
          )}
        </div>
      )}

      <div className="mb-2.5 flex items-center justify-between text-sm">
        <span className="font-bold tabular-nums">{formatarMoeda(totalPedido(pedido))}</span>
        {podeExcluir && (
          <Botao variante="texto" onClick={onExcluir} aria-label={`Excluir o pedido de ${pedido.mesa}`}>
            Excluir
          </Botao>
        )}
      </div>

      {acao && (
        <Botao variante={acao.variante} cheio onClick={onAvancar} disabled={ocupado}>
          {acao.rotulo}
        </Botao>
      )}
    </article>
  );
}
