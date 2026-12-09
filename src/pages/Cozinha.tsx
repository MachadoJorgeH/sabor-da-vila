import { Link } from "react-router-dom";
import { usePedidos } from "../hooks/usePedidos";
import { useAgora } from "../hooks/useAgora";
import { ACAO_DO_STATUS } from "../types/pedido";
import type { Pedido, StatusPedido } from "../types/pedido";
import Botao from "../components/ui/Botao";
import Regua from "../components/ui/Regua";
import { formatarCronometro, minutosDesde, nivelDoTempo, textoHaQuanto } from "../utils/tempoPedido";

const COLUNAS: { status: StatusPedido; titulo: string; borda: string }[] = [
  { status: "recebido", titulo: "Recebido", borda: "border-cozinha-texto" },
  { status: "em_preparo", titulo: "Em preparo", borda: "border-cozinha-preparo" },
  { status: "pronto", titulo: "Pronto", borda: "border-cozinha-pronto" },
];

const COR_DO_TEMPO = {
  normal: "text-tinta",
  aviso: "text-ambar",
  urgente: "text-tomate",
} as const;

interface TicketProps {
  pedido: Pedido;
  agora: Date;
  ocupado: boolean;
  onAvancar: () => void;
}

function Ticket({ pedido, agora, ocupado, onAvancar }: TicketProps) {
  const minutos = minutosDesde(pedido.criadoEm, agora);
  const nivel = nivelDoTempo(minutos);
  const pronto = pedido.status === "pronto";
  const acao = pronto ? null : ACAO_DO_STATUS[pedido.status];

  return (
    <article
      className={`claro rounded-lg bg-cozinha-comanda p-4 ${!pronto && nivel === "urgente" ? "ring-4 ring-tomate" : ""}`}
    >
      <div className="flex items-baseline justify-between gap-3">
        <h3 className="font-display largura-estreita text-[44px] font-extrabold leading-none break-words">
          {pedido.mesa}
        </h3>
        {pronto ? (
          <span className="font-display largura-estreita text-[30px] font-extrabold text-ok">pronto</span>
        ) : (
          <span
            className={`font-display largura-estreita text-[34px] font-extrabold tabular-nums ${COR_DO_TEMPO[nivel]}`}
          >
            {formatarCronometro(minutos)}
          </span>
        )}
      </div>

      <ul className="my-3 space-y-1 text-[21px]">
        {pedido.itens.map((item, i) => (
          <li key={i} className="flex gap-2">
            <span className="min-w-9 font-bold tabular-nums">{item.quantidade}×</span>
            <span>{item.nome}</span>
          </li>
        ))}
      </ul>

      {pedido.observacao && (
        <p className="mb-3 rounded-md bg-tomate-claro px-3 py-2.5 text-lg font-semibold text-tomate-texto">
          {pedido.observacao}
        </p>
      )}

      {acao ? (
        <>
          <div className="mb-3.5">
            <Regua minutos={minutos} grossa />
          </div>
          <Botao variante="verde" grande cheio onClick={onAvancar} disabled={ocupado}>
            {acao.rotulo}
          </Botao>
        </>
      ) : (
        <p className="pt-1 text-center text-[17px] font-semibold text-ok">Aguardando o garçom</p>
      )}
    </article>
  );
}

export default function Cozinha() {
  const { pedidos, avancando, avancarStatus } = usePedidos();
  const agora = useAgora(1000);

  const naFila = pedidos.filter((p) => p.status === "recebido" || p.status === "em_preparo");
  const maisAntigo = naFila.reduce(
    (maior, p) => Math.max(maior, minutosDesde(p.criadoEm, agora)),
    0,
  );

  function pedirTelaCheia() {
    document.documentElement.requestFullscreen?.().catch(() => {});
  }

  return (
    <div className="flex h-dvh flex-col overflow-hidden bg-verde-fundo px-4 py-4 text-cozinha-texto md:px-6 md:py-5">
      <header className="mb-4 flex flex-wrap items-center justify-between gap-x-6 gap-y-2">
        <div className="flex items-center gap-4">
          <Link
            to="/pedidos"
            className="rounded-md border border-white/25 px-3 py-1.5 text-sm hover:bg-white/10 focus-visible:outline-2 focus-visible:outline-ouro"
          >
            Voltar
          </Link>
          <h1 className="font-display largura-larga text-[30px] font-extrabold">Cozinha</h1>
        </div>

        <p className="text-lg text-cozinha-suave">
          <b className="text-white tabular-nums">{naFila.length}</b> na fila
          {naFila.length > 0 && (
            <>
              {" "}
              · mais antigo <b className="text-white">{textoHaQuanto(maisAntigo)}</b>
            </>
          )}
        </p>

        <div className="flex items-center gap-4">
          <button
            type="button"
            onClick={pedirTelaCheia}
            className="rounded-md border border-white/25 px-3 py-1.5 text-sm hover:bg-white/10 focus-visible:outline-2 focus-visible:outline-ouro"
          >
            Tela cheia
          </button>
          <span className="font-display largura-estreita text-[40px] font-extrabold leading-none tabular-nums">
            {agora.toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" })}
          </span>
        </div>
      </header>

      <div className="grid min-h-0 flex-1 grid-cols-1 gap-5 md:grid-cols-3">
        {COLUNAS.map(({ status, titulo, borda }) => {
          const lista = pedidos.filter((p) => p.status === status);
          return (
            <section key={status} className="flex min-h-0 flex-col">
              <h2 className={`mb-3.5 flex justify-between border-b-[3px] pb-2.5 text-xl font-bold ${borda}`}>
                {titulo}
                <span className="tabular-nums">{lista.length}</span>
              </h2>
              <div className="min-h-0 flex-1 space-y-3.5 overflow-y-auto pb-2">
                {lista.map((pedido) => (
                  <Ticket
                    key={pedido.id}
                    pedido={pedido}
                    agora={agora}
                    ocupado={avancando.has(pedido.id ?? "")}
                    onAvancar={() => avancarStatus(pedido)}
                  />
                ))}
                {lista.length === 0 && <p className="py-8 text-center text-lg text-cozinha-suave">Nada por aqui</p>}
              </div>
            </section>
          );
        })}
      </div>
    </div>
  );
}
