import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { usePedidos } from "../hooks/usePedidos";
import { useCardapio } from "../hooks/useCardapio";
import { useAgora } from "../hooks/useAgora";
import { useEhAdmin } from "../context/useAuth";
import { LABEL_STATUS } from "../types/pedido";
import type { Pedido, StatusPedido } from "../types/pedido";
import { inicioDoDiaOperacional } from "../utils/diaOperacional";
import { formatarDiaPorExtenso } from "../utils/formatDate";
import TopoPagina from "../components/ui/TopoPagina";
import Botao from "../components/ui/Botao";
import Abas from "../components/ui/Abas";
import { classesBotao } from "../components/ui/estilos";
import ComandaPedido from "../components/pedidos/ComandaPedido";
import ListaEntregues from "../components/pedidos/ListaEntregues";
import NovoPedido from "../components/pedidos/NovoPedido";
import ConfirmarExclusao from "../components/ConfirmarExclusao";

const STATUS: StatusPedido[] = ["recebido", "em_preparo", "pronto", "entregue"];
const ATIVOS: StatusPedido[] = ["recebido", "em_preparo", "pronto"];

const BORDA_DO_STATUS: Record<StatusPedido, string> = {
  recebido: "border-tinta",
  em_preparo: "border-ambar",
  pronto: "border-ok",
  entregue: "border-linha text-tinta-suave",
};

function CabecalhoColuna({ status, quantidade }: { status: StatusPedido; quantidade: number }) {
  return (
    <h2
      className={`mb-3 flex items-center justify-between border-b-2 px-0.5 pb-2.5 text-[15px] font-bold ${BORDA_DO_STATUS[status]}`}
    >
      {status === "entregue" ? "Entregues hoje" : LABEL_STATUS[status]}
      <span className="text-tinta-suave tabular-nums">{quantidade}</span>
    </h2>
  );
}

export default function Pedidos() {
  const { pedidos, salvando, avancando, criar, avancarStatus, remover } = usePedidos();
  const { itens: cardapio } = useCardapio();
  const ehAdmin = useEhAdmin();
  const agora = useAgora(30_000);

  const [novoAberto, setNovoAberto] = useState(false);
  const [pedidoExcluindo, setPedidoExcluindo] = useState<Pedido | null>(null);

  const [searchParams, setSearchParams] = useSearchParams();
  const parametro = searchParams.get("status") as StatusPedido | null;
  const abaMobile: StatusPedido = parametro && STATUS.includes(parametro) ? parametro : "recebido";

  function mudarAba(status: StatusPedido) {
    setSearchParams(status === "recebido" ? {} : { status });
  }

  const doStatus = (status: StatusPedido) => pedidos.filter((p) => p.status === status);
  const entregues = doStatus("entregue");

  async function confirmarExclusao() {
    if (!pedidoExcluindo) return;
    await remover(pedidoExcluindo);
    setPedidoExcluindo(null);
  }

  function renderComandas(status: StatusPedido) {
    const lista = doStatus(status);
    if (lista.length === 0) {
      return <p className="py-6 text-center text-sm text-tinta-suave">Nenhum pedido aqui.</p>;
    }
    return (
      <div className="flex flex-col gap-3">
        {lista.map((pedido) => (
          <ComandaPedido
            key={pedido.id}
            pedido={pedido}
            agora={agora}
            podeExcluir
            ocupado={avancando.has(pedido.id ?? "")}
            onAvancar={() => avancarStatus(pedido)}
            onExcluir={() => setPedidoExcluindo(pedido)}
          />
        ))}
      </div>
    );
  }

  const entreguesLista = (
    <ListaEntregues pedidos={entregues} podeExcluir={ehAdmin} onExcluir={setPedidoExcluindo} />
  );

  return (
    <div className="pb-24 md:pb-0">
      <TopoPagina
        titulo="Pedidos"
        subtitulo={`${formatarDiaPorExtenso(inicioDoDiaOperacional(agora))} · dia aberto desde 5h`}
      >
        <Link to="/cozinha" target="_blank" rel="noopener" className={`${classesBotao()} max-sm:hidden`}>
          Abrir tela da cozinha
        </Link>
        <Botao variante="principal" className="max-md:hidden" onClick={() => setNovoAberto(true)}>
          Novo pedido
        </Botao>
      </TopoPagina>

      <div className="lg:hidden">
        <Abas
          rotulo="Situação dos pedidos"
          className="mb-4"
          ativa={abaMobile}
          onMudar={mudarAba}
          abas={STATUS.map((status) => ({
            valor: status,
            rotulo: LABEL_STATUS[status],
            contagem: doStatus(status).length,
          }))}
        />
        {abaMobile === "entregue" ? entreguesLista : renderComandas(abaMobile)}
      </div>

      <div className="hidden gap-4 lg:grid lg:grid-cols-3 xl:grid-cols-[repeat(3,minmax(0,1fr))_250px]">
        {ATIVOS.map((status) => (
          <section key={status} className="min-w-0">
            <CabecalhoColuna status={status} quantidade={doStatus(status).length} />
            {renderComandas(status)}
          </section>
        ))}
        <section className="min-w-0 lg:col-span-3 xl:col-span-1">
          <CabecalhoColuna status="entregue" quantidade={entregues.length} />
          {entreguesLista}
        </section>
      </div>

      <div className="fixed inset-x-0 bottom-0 z-10 border-t border-linha bg-cartao px-4 pt-3 pb-4 md:hidden">
        <Botao variante="principal" cheio onClick={() => setNovoAberto(true)}>
          Novo pedido
        </Botao>
      </div>

      <NovoPedido
        aberto={novoAberto}
        onFechar={() => setNovoAberto(false)}
        cardapio={cardapio}
        salvando={salvando}
        onEnviar={criar}
      />

      <ConfirmarExclusao
        aberto={pedidoExcluindo !== null}
        titulo="Excluir pedido"
        ocupado={salvando}
        onCancelar={() => setPedidoExcluindo(null)}
        onConfirmar={confirmarExclusao}
      >
        <p>
          Excluir o pedido de <b>{pedidoExcluindo?.mesa}</b>?
        </p>
        {pedidoExcluindo?.status === "entregue" && (
          <p className="mt-2 text-tinta-suave">A venda desse pedido também sai do financeiro.</p>
        )}
        <p className="mt-2 text-tinta-suave">A exclusão fica registrada nos logs.</p>
      </ConfirmarExclusao>
    </div>
  );
}
