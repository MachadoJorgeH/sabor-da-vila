import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "../context/useAuth";
import { ApiError } from "../api/client";
import Botao from "../components/ui/Botao";
import Campo from "../components/ui/Campo";
import { classeCampo } from "../components/ui/estilos";
import logo from "../assets/logo.png";

function mensagemDeErro(erro: unknown): string {
  if (erro instanceof ApiError && erro.status === 429) {
    return "Muitas tentativas seguidas. Espere um minuto e tente de novo.";
  }
  if (erro instanceof ApiError && erro.status === 401) {
    return "E-mail ou senha incorretos.";
  }
  return "Não foi possível entrar agora. Confira a internet e tente de novo.";
}

export default function Login() {
  const navigate = useNavigate();
  const { entrar } = useAuth();
  const [email, setEmail] = useState("");
  const [senha, setSenha] = useState("");
  const [erro, setErro] = useState("");
  const [entrando, setEntrando] = useState(false);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setErro("");
    setEntrando(true);

    try {
      await entrar(email, senha);
      navigate("/pedidos");
    } catch (falha) {
      setErro(mensagemDeErro(falha));
    } finally {
      setEntrando(false);
    }
  }

  return (
    <div className="flex min-h-dvh flex-col bg-papel md:flex-row">
      <div className="fundo-folhas flex items-center justify-center px-6 py-8 md:w-[42%] md:flex-col md:gap-6 md:py-12">
        <img
          src={logo}
          alt="Sabor da Vila"
          width={220}
          height={220}
          className="h-28 w-28 object-contain md:h-56 md:w-56"
        />
        <p className="hidden max-w-xs text-center text-lateral-texto md:block">
          Pedidos, cozinha, estoque e caixa do Sabor da Vila em um só lugar.
        </p>
      </div>

      <div className="flex flex-1 items-start justify-center px-4 py-10 md:items-center">
        <form
          onSubmit={handleSubmit}
          className="w-full max-w-sm rounded-lg border border-linha bg-cartao p-6 md:p-8"
        >
          <h1 className="font-display largura-larga text-[28px] font-extrabold leading-none">
            Entrar no painel
          </h1>
          <p className="mt-2 text-tinta-suave">
            Use o e-mail e a senha que o administrador cadastrou para você.
          </p>

          <div className="mt-6 space-y-4">
            <Campo rotulo="E-mail">
              <input
                type="email"
                name="email"
                autoComplete="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
                className={classeCampo}
              />
            </Campo>

            <Campo rotulo="Senha">
              <input
                type="password"
                name="password"
                autoComplete="current-password"
                value={senha}
                onChange={(e) => setSenha(e.target.value)}
                required
                className={classeCampo}
              />
            </Campo>

            {erro && (
              <p role="alert" className="rounded-md bg-tomate-claro px-3 py-2 text-sm font-semibold text-tomate-texto">
                {erro}
              </p>
            )}

            <Botao type="submit" variante="principal" cheio disabled={entrando}>
              {entrando ? "Entrando…" : "Entrar"}
            </Botao>
          </div>
        </form>
      </div>
    </div>
  );
}
