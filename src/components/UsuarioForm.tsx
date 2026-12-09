import { useState } from "react";
import { Eye, EyeOff } from "lucide-react";
import Botao from "./ui/Botao";
import Campo from "./ui/Campo";
import { classeCampo } from "./ui/estilos";
import { ApiError } from "../api/client";
import { ROLES, LABEL_ROLE } from "../types/usuario";
import type { Usuario, RoleUsuario } from "../types/usuario";

interface UsuarioFormProps {
  inicial?: Usuario;
  salvando: boolean;
  onSubmit: (dados: {
    email: string;
    senha: string;
    nome: string;
    role: RoleUsuario;
  }) => void | Promise<void>;
}

export default function UsuarioForm({ inicial, salvando, onSubmit }: UsuarioFormProps) {
  const editando = inicial !== undefined;
  const [email, setEmail] = useState(inicial?.email ?? "");
  const [nome, setNome] = useState(inicial?.nome ?? "");
  const [senha, setSenha] = useState("");
  const [role, setRole] = useState<RoleUsuario>(inicial?.role ?? "operator");
  const [erro, setErro] = useState("");
  const [mostrarSenha, setMostrarSenha] = useState(false);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!nome) return;
    if (!editando && (!email || !senha)) return;

    setErro("");
    try {
      await onSubmit({ email, senha, nome, role });
    } catch (err) {
      if (err instanceof ApiError && err.code === "duplicate_email") {
        setErro("Este e-mail já está cadastrado.");
      } else if (err instanceof ApiError) {
        setErro(err.message);
      } else {
        setErro("Erro ao salvar. Tente de novo.");
      }
      return;
    }

    setSenha("");
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      {editando ? (
        <div>
          <span className="mb-1.5 block text-[13.5px] font-semibold">E-mail</span>
          <p className="truncate text-tinta-suave">{email}</p>
        </div>
      ) : (
        <Campo rotulo="E-mail">
          <input
            type="email"
            autoComplete="off"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="nome@exemplo.com"
            className={classeCampo}
          />
        </Campo>
      )}

      <Campo rotulo="Nome">
        <input
          autoComplete="off"
          value={nome}
          onChange={(e) => setNome(e.target.value)}
          placeholder="Ex.: Maria"
          className={classeCampo}
        />
      </Campo>

      <Campo rotulo="Função">
        <select value={role} onChange={(e) => setRole(e.target.value as RoleUsuario)} className={classeCampo}>
          {ROLES.map((r) => (
            <option key={r} value={r}>{LABEL_ROLE[r]}</option>
          ))}
        </select>
      </Campo>

      <Campo rotulo={editando ? "Nova senha (opcional)" : "Senha"}>
        <div className="relative">
          <input
            type={mostrarSenha ? "text" : "password"}
            autoComplete="new-password"
            value={senha}
            onChange={(e) => setSenha(e.target.value)}
            placeholder={editando ? "Deixe em branco para manter a atual" : "Mínimo de 6 caracteres"}
            className={`${classeCampo} pr-11`}
          />
          <button
            type="button"
            onClick={() => setMostrarSenha((v) => !v)}
            aria-label={mostrarSenha ? "Esconder senha" : "Mostrar senha"}
            className="absolute top-1/2 right-2 -translate-y-1/2 rounded p-1 text-tinta-suave hover:text-tinta focus-visible:outline-2 focus-visible:outline-ouro"
          >
            {mostrarSenha ? <EyeOff size={16} /> : <Eye size={16} />}
          </button>
        </div>
      </Campo>

      {erro && (
        <p role="alert" className="rounded-md bg-tomate-claro px-3 py-2 text-sm font-semibold text-tomate-texto">
          {erro}
        </p>
      )}

      <Botao type="submit" variante="principal" cheio disabled={salvando}>
        {editando ? "Salvar alterações" : "Adicionar usuário"}
      </Botao>
    </form>
  );
}
