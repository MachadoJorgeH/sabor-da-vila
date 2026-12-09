import { useState } from "react";
import { useGastos } from "../hooks/useGastos";
import { useEhAdmin } from "../context/useAuth";
import type { Gasto } from "../types/gasto";
import { formatarDataHoraISO } from "../utils/formatDate";
import { formatarMoeda } from "../utils/formatCurrency";
import Modal from "../components/Modal";
import ConfirmarExclusao from "../components/ConfirmarExclusao";
import GastoForm from "../components/GastoForm";
import TopoPagina from "../components/ui/TopoPagina";
import Botao from "../components/ui/Botao";

type DadosGasto = Omit<Gasto, "id" | "criadoEm">;

export default function Gastos() {
  const { gastos, salvando, adicionar, atualizar, remover } = useGastos();
  const ehAdmin = useEhAdmin();
  const [criando, setCriando] = useState(false);
  const [gastoEditando, setGastoEditando] = useState<Gasto | null>(null);
  const [gastoExcluindo, setGastoExcluindo] = useState<Gasto | null>(null);

  async function handleCriar(dados: DadosGasto) {
    await adicionar(dados);
    setCriando(false);
  }

  async function handleSalvarEdicao(dados: DadosGasto) {
    if (!gastoEditando?.id) return;
    await atualizar(gastoEditando.id, dados);
    setGastoEditando(null);
  }

  async function handleConfirmarExclusao() {
    if (!gastoExcluindo) return;
    await remover(gastoExcluindo);
    setGastoExcluindo(null);
  }

  const total = gastos.reduce((soma, gasto) => soma + gasto.valor, 0);

  return (
    <div>
      <TopoPagina
        titulo="Gastos"
        subtitulo={`${gastos.length} ${gastos.length === 1 ? "lançamento" : "lançamentos"} · ${formatarMoeda(total)} no total`}
      >
        <Botao variante="principal" onClick={() => setCriando(true)}>
          Lançar gasto
        </Botao>
      </TopoPagina>

      <ul className="rounded-lg border border-linha bg-cartao">
        {gastos.map((gasto) => (
          <li key={gasto.id} className="flex flex-wrap items-center gap-x-3 gap-y-1 border-b border-linha px-4 py-3 last:border-b-0">
            <div className="min-w-0 flex-1">
              <p className="font-medium">{gasto.descricao}</p>
              <p className="text-[13px] text-tinta-suave">
                {gasto.categoria} · {formatarDataHoraISO(gasto.criadoEm)}
              </p>
            </div>
            <span className="shrink-0 font-semibold tabular-nums">{formatarMoeda(gasto.valor)}</span>
            {ehAdmin && (
              <div className="flex w-full justify-end gap-4 sm:w-auto sm:gap-3 sm:pl-1">
                <Botao variante="texto" onClick={() => setGastoEditando(gasto)} aria-label={`Editar ${gasto.descricao}`}>
                  Editar
                </Botao>
                <Botao variante="texto" onClick={() => setGastoExcluindo(gasto)} aria-label={`Excluir ${gasto.descricao}`}>
                  Excluir
                </Botao>
              </div>
            )}
          </li>
        ))}

        {gastos.length === 0 && (
          <li className="px-4 py-10 text-center text-tinta-suave">Nenhum gasto lançado ainda.</li>
        )}
      </ul>

      <Modal aberto={criando} onFechar={() => setCriando(false)} titulo="Lançar gasto">
        {criando && <GastoForm salvando={salvando} onSubmit={handleCriar} />}
      </Modal>

      <Modal aberto={gastoEditando !== null} onFechar={() => setGastoEditando(null)} titulo="Editar gasto">
        {gastoEditando && <GastoForm inicial={gastoEditando} salvando={salvando} onSubmit={handleSalvarEdicao} />}
      </Modal>

      <ConfirmarExclusao
        aberto={gastoExcluindo !== null}
        titulo="Excluir gasto"
        ocupado={salvando}
        onCancelar={() => setGastoExcluindo(null)}
        onConfirmar={handleConfirmarExclusao}
      >
        <p>
          Excluir o gasto <b>{gastoExcluindo?.descricao}</b> de {formatarMoeda(gastoExcluindo?.valor ?? 0)}?
        </p>
      </ConfirmarExclusao>
    </div>
  );
}
