import { useMemo } from "react";
import { useSearchParams } from "react-router-dom";
import { useLogs } from "../hooks/useLogs";
import { LABEL_ENTIDADE } from "../types/log";
import type { AcaoLog, EntidadeLog } from "../types/log";
import { diaOperacionalISO } from "../utils/diaOperacional";
import { formatarDiaPorExtenso, formatarHoraISO } from "../utils/formatDate";
import { normalizar } from "../utils/texto";
import TopoPagina from "../components/ui/TopoPagina";
import Botao from "../components/ui/Botao";
import Campo from "../components/ui/Campo";
import { classeCampo } from "../components/ui/estilos";

const COR_ACAO: Record<AcaoLog, string> = {
  criar: "text-ok",
  atualizar: "text-ouro-forte",
  remover: "text-tomate",
};

const ENTIDADES = Object.keys(LABEL_ENTIDADE) as EntidadeLog[];

function Descricao({ texto, acao }: { texto: string; acao: AcaoLog }) {
  const espaco = texto.indexOf(" ");
  const verbo = espaco === -1 ? texto : texto.slice(0, espaco);
  const resto = espaco === -1 ? "" : texto.slice(espaco);

  return (
    <p>
      <em className={`not-italic font-bold ${COR_ACAO[acao]}`}>
        {verbo.charAt(0).toUpperCase()}
        {verbo.slice(1)}
      </em>
      {resto}
    </p>
  );
}

function dataLocal(iso: string): Date {
  const [ano, mes, dia] = iso.split("-").map(Number);
  return new Date(ano, mes - 1, dia);
}

export default function Logs() {
  const [searchParams, setSearchParams] = useSearchParams();

  const data = searchParams.get("data") ?? diaOperacionalISO();
  const entidadeParam = searchParams.get("entidade") as EntidadeLog | null;
  const entidade = entidadeParam && ENTIDADES.includes(entidadeParam) ? entidadeParam : "todos";
  const busca = searchParams.get("q") ?? "";

  const { logs, carregando } = useLogs(data);

  function atualizarFiltro(chave: string, valor: string) {
    const proximos = new URLSearchParams(searchParams);
    if (valor && valor !== "todos") proximos.set(chave, valor);
    else proximos.delete(chave);
    setSearchParams(proximos);
  }

  const filtrados = useMemo(() => {
    const termo = normalizar(busca.trim());
    return logs.filter((log) => {
      if (entidade !== "todos" && log.entidade !== entidade) return false;
      if (!termo) return true;
      return normalizar(log.descricao).includes(termo) || normalizar(log.usuarioEmail).includes(termo);
    });
  }, [logs, entidade, busca]);

  return (
    <div>
      <TopoPagina
        titulo="Logs"
        subtitulo="Tudo o que foi criado, alterado ou excluído. Ninguém consegue editar este registro."
      />

      <div className="mb-4 grid gap-3 rounded-lg border border-linha bg-cartao p-3.5 sm:grid-cols-[180px_200px_1fr_auto] sm:items-end">
        <Campo rotulo="Dia">
          <input
            type="date"
            value={data}
            onChange={(e) => atualizarFiltro("data", e.target.value)}
            className={classeCampo}
          />
        </Campo>
        <Campo rotulo="Área">
          <select
            value={entidade}
            onChange={(e) => atualizarFiltro("entidade", e.target.value)}
            className={classeCampo}
          >
            <option value="todos">Todas</option>
            {ENTIDADES.map((e) => (
              <option key={e} value={e}>{LABEL_ENTIDADE[e]}</option>
            ))}
          </select>
        </Campo>
        <Campo rotulo="Buscar">
          <input
            type="search"
            value={busca}
            onChange={(e) => atualizarFiltro("q", e.target.value)}
            placeholder="Descrição ou pessoa"
            className={classeCampo}
          />
        </Campo>
        <Botao onClick={() => setSearchParams({})}>Limpar</Botao>
      </div>

      <section className="rounded-lg border border-linha bg-cartao">
        <h2 className="flex justify-between border-b border-linha px-4 py-3 font-bold">
          {formatarDiaPorExtenso(dataLocal(data))}
          <span className="font-medium text-tinta-suave">
            {carregando ? "Carregando…" : `${filtrados.length} ${filtrados.length === 1 ? "registro" : "registros"}`}
          </span>
        </h2>
        <ul>
          {filtrados.map((log) => (
            <li key={log.id} className="grid grid-cols-[52px_1fr] gap-3.5 border-b border-linha px-4 py-3 last:border-b-0">
              <time className="pt-px font-semibold text-tinta-suave tabular-nums">{formatarHoraISO(log.criadoEm)}</time>
              <div className="min-w-0 break-words">
                <Descricao texto={log.descricao} acao={log.acao} />
                <small className="text-[13px] text-tinta-suave">
                  {log.usuarioEmail} · {LABEL_ENTIDADE[log.entidade]}
                </small>
              </div>
            </li>
          ))}
          {!carregando && filtrados.length === 0 && (
            <li className="px-4 py-10 text-center text-tinta-suave">Nenhum registro nesse dia com esses filtros.</li>
          )}
        </ul>
      </section>
    </div>
  );
}
