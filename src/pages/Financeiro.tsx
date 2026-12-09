import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer, Legend } from "recharts";
import { useFinanceiro } from "../hooks/useFinanceiro";
import { formatarMoeda } from "../utils/formatCurrency";
import TopoPagina from "../components/ui/TopoPagina";

function CardResumo({ titulo, vendas, gastos }: { titulo: string; vendas: number; gastos: number }) {
  const saldo = vendas - gastos;

  return (
    <section className="rounded-lg border border-linha bg-cartao p-4 md:p-5">
      <h2 className="font-bold">{titulo}</h2>
      <dl className="mt-3 space-y-1.5 text-[15px]">
        <div className="flex justify-between">
          <dt className="text-tinta-suave">Vendas</dt>
          <dd className="font-semibold tabular-nums">{formatarMoeda(vendas)}</dd>
        </div>
        <div className="flex justify-between">
          <dt className="text-tinta-suave">Gastos</dt>
          <dd className="font-semibold tabular-nums">{formatarMoeda(gastos)}</dd>
        </div>
        <div className="flex items-baseline justify-between border-t border-linha pt-2.5">
          <dt className="font-semibold">{saldo >= 0 ? "Sobrou" : "Faltou"}</dt>
          <dd
            className={`font-display largura-estreita text-[26px] font-extrabold tabular-nums ${
              saldo >= 0 ? "text-ok" : "text-tomate"
            }`}
          >
            {formatarMoeda(Math.abs(saldo))}
          </dd>
        </div>
      </dl>
    </section>
  );
}

export default function Financeiro() {
  const {
    mesSelecionado,
    irParaMesAnterior,
    irParaProximoMes,
    podeAvancar,
    ehMesAtual,
    resumoHoje,
    resumoSemana,
    resumoMes,
    chartData,
    porCanalMes,
  } = useFinanceiro();

  const nomeMes = mesSelecionado.toLocaleDateString("pt-BR", { month: "long", year: "numeric" });
  const labelMes = nomeMes.charAt(0).toUpperCase() + nomeMes.slice(1);

  const classeSeta =
    "rounded-md border border-linha bg-cartao px-3 py-2 text-[15px] font-semibold hover:bg-papel disabled:opacity-40 focus-visible:outline-2 focus-visible:outline-ouro";

  return (
    <div>
      <TopoPagina titulo="Financeiro" subtitulo="Vendas e gastos contados pelo dia do restaurante, que vira às 5h.">
        <div className="flex items-center gap-2">
          <button type="button" onClick={irParaMesAnterior} aria-label="Mês anterior" className={classeSeta}>
            ‹
          </button>
          <span className="min-w-40 text-center font-semibold">{labelMes}</span>
          <button
            type="button"
            onClick={irParaProximoMes}
            disabled={!podeAvancar}
            aria-label="Próximo mês"
            className={classeSeta}
          >
            ›
          </button>
        </div>
      </TopoPagina>

      <div className="space-y-4 md:space-y-5">
        {ehMesAtual ? (
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
            <CardResumo titulo="Hoje" vendas={resumoHoje.vendas} gastos={resumoHoje.gastos} />
            <CardResumo titulo="Últimos 7 dias" vendas={resumoSemana.vendas} gastos={resumoSemana.gastos} />
            <CardResumo titulo={labelMes} vendas={resumoMes.vendas} gastos={resumoMes.gastos} />
          </div>
        ) : (
          <CardResumo titulo={labelMes} vendas={resumoMes.vendas} gastos={resumoMes.gastos} />
        )}

        <section className="rounded-lg border border-linha bg-cartao p-4 md:p-5">
          <h2 className="mb-3 font-bold">Vendas por canal no mês</h2>
          <dl className="grid grid-cols-2 gap-4">
            <div>
              <dt className="text-sm text-tinta-suave">Salão</dt>
              <dd className="text-lg font-semibold tabular-nums">{formatarMoeda(porCanalMes.salao)}</dd>
            </div>
            <div>
              <dt className="text-sm text-tinta-suave">App / Delivery</dt>
              <dd className="text-lg font-semibold tabular-nums">{formatarMoeda(porCanalMes.app)}</dd>
            </div>
          </dl>
        </section>

        <section className="rounded-lg border border-linha bg-cartao p-4 md:p-5">
          <h2 className="mb-4 font-bold">Vendas e gastos por dia</h2>
          <ResponsiveContainer width="100%" height={260}>
            <BarChart data={chartData} margin={{ left: 0, right: 4 }} barGap={2}>
              <CartesianGrid vertical={false} stroke="var(--color-linha)" />
              <XAxis dataKey="dia" stroke="var(--color-tinta-suave)" fontSize={12} tickLine={false} axisLine={false} />
              <YAxis
                stroke="var(--color-tinta-suave)"
                fontSize={12}
                width={56}
                tickLine={false}
                axisLine={false}
                tickFormatter={(valor: number) => `R$ ${valor.toLocaleString("pt-BR")}`}
              />
              <Tooltip
                cursor={{ fill: "var(--color-papel)" }}
                formatter={(valor) => formatarMoeda(Number(valor))}
                labelFormatter={(dia) => `Dia ${dia}`}
                contentStyle={{
                  backgroundColor: "var(--color-cartao)",
                  border: "1px solid var(--color-linha)",
                  borderRadius: 8,
                  color: "var(--color-tinta)",
                }}
                labelStyle={{ color: "var(--color-tinta)", fontWeight: 600 }}
                itemStyle={{ color: "var(--color-tinta)" }}
              />
              <Legend
                itemSorter={null}
                wrapperStyle={{ fontSize: 13 }}
                formatter={(nome) => <span className="text-tinta">{nome}</span>}
              />
              <Bar dataKey="vendas" fill="var(--color-grafico-vendas)" name="Vendas" radius={[4, 4, 0, 0]} />
              <Bar dataKey="gastos" fill="var(--color-grafico-gastos)" name="Gastos" radius={[4, 4, 0, 0]} />
            </BarChart>
          </ResponsiveContainer>
        </section>
      </div>
    </div>
  );
}
