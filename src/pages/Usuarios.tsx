import { useState } from "react";
import { useUsuarios } from "../hooks/useUsuarios";
import { useAuth } from "../context/useAuth";
import { LABEL_ROLE } from "../types/usuario";
import type { Usuario, RoleUsuario } from "../types/usuario";
import Modal from "../components/Modal";
import ConfirmarExclusao from "../components/ConfirmarExclusao";
import UsuarioForm from "../components/UsuarioForm";
import TopoPagina from "../components/ui/TopoPagina";
import Botao from "../components/ui/Botao";

interface DadosUsuario {
  email: string;
  senha: string;
  nome: string;
  role: RoleUsuario;
}

export default function Usuarios() {
  const { usuarios, salvando, adicionar, atualizar, remover } = useUsuarios();
  const { usuario: usuarioAtual } = useAuth();
  const [criando, setCriando] = useState(false);
  const [usuarioEditando, setUsuarioEditando] = useState<Usuario | null>(null);
  const [usuarioExcluindo, setUsuarioExcluindo] = useState<Usuario | null>(null);

  async function handleCriar(dados: DadosUsuario) {
    await adicionar(dados);
    setCriando(false);
  }

  async function handleSalvarEdicao(dados: DadosUsuario) {
    if (!usuarioEditando) return;
    await atualizar(usuarioEditando.id, {
      nome: dados.nome,
      role: dados.role,
      senha: dados.senha || undefined,
    });
    setUsuarioEditando(null);
  }

  async function handleConfirmarExclusao() {
    if (!usuarioExcluindo) return;
    await remover(usuarioExcluindo.id);
    setUsuarioExcluindo(null);
  }

  return (
    <div>
      <TopoPagina
        titulo="Usuários"
        subtitulo={`${usuarios.length} ${usuarios.length === 1 ? "pessoa tem" : "pessoas têm"} acesso ao painel`}
      >
        <Botao variante="principal" onClick={() => setCriando(true)}>
          Novo usuário
        </Botao>
      </TopoPagina>

      <ul className="rounded-lg border border-linha bg-cartao">
        {usuarios.map((u) => (
          <li key={u.id} className="flex items-center gap-3 border-b border-linha px-4 py-3 last:border-b-0">
            <div className="min-w-0 flex-1">
              <p className="font-medium">
                {u.nome}
                {u.id === usuarioAtual?.id && <span className="ml-1.5 text-tinta-suave">(você)</span>}
              </p>
              <p className="truncate text-[13px] text-tinta-suave">
                {u.email} · {LABEL_ROLE[u.role]}
              </p>
            </div>
            <div className="flex shrink-0 gap-3">
              <Botao variante="texto" onClick={() => setUsuarioEditando(u)} aria-label={`Editar ${u.nome}`}>
                Editar
              </Botao>
              {u.id !== usuarioAtual?.id && (
                <Botao variante="texto" onClick={() => setUsuarioExcluindo(u)} aria-label={`Excluir ${u.nome}`}>
                  Excluir
                </Botao>
              )}
            </div>
          </li>
        ))}

        {usuarios.length === 0 && (
          <li className="px-4 py-10 text-center text-tinta-suave">Nenhum usuário cadastrado.</li>
        )}
      </ul>

      <Modal aberto={criando} onFechar={() => setCriando(false)} titulo="Novo usuário">
        {criando && <UsuarioForm salvando={salvando} onSubmit={handleCriar} />}
      </Modal>

      <Modal aberto={usuarioEditando !== null} onFechar={() => setUsuarioEditando(null)} titulo="Editar usuário">
        {usuarioEditando && (
          <UsuarioForm inicial={usuarioEditando} salvando={salvando} onSubmit={handleSalvarEdicao} />
        )}
      </Modal>

      <ConfirmarExclusao
        aberto={usuarioExcluindo !== null}
        titulo="Excluir usuário"
        ocupado={salvando}
        onCancelar={() => setUsuarioExcluindo(null)}
        onConfirmar={handleConfirmarExclusao}
      >
        <p>
          Tirar o acesso de <b>{usuarioExcluindo?.nome}</b> ({usuarioExcluindo?.email})?
        </p>
        <p className="mt-2 text-tinta-suave">O que essa pessoa fez continua nos logs.</p>
      </ConfirmarExclusao>
    </div>
  );
}
