import { useState } from "react";
import Botao from "./ui/Botao";
import Campo from "./ui/Campo";
import { classeCampo } from "./ui/estilos";
import { CATEGORIAS_GASTO } from "../types/gasto";
import type { Gasto, CategoriaGasto } from "../types/gasto";

interface GastoFormProps {
  inicial?: Gasto;
  salvando: boolean;
  onSubmit: (dados: Omit<Gasto, "id" | "criadoEm">) => void | Promise<void>;
}

export default function GastoForm({ inicial, salvando, onSubmit }: GastoFormProps) {
  const editando = inicial !== undefined;
  const [descricao, setDescricao] = useState(inicial?.descricao ?? "");
  const [valor, setValor] = useState(inicial ? String(inicial.valor) : "");
  const [categoria, setCategoria] = useState<CategoriaGasto>(
    inicial?.categoria ?? CATEGORIAS_GASTO[0],
  );

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!descricao || !valor) return;
    await onSubmit({ descricao, valor: Number(valor), categoria });
    if (!editando) {
      setDescricao("");
      setValor("");
      setCategoria(CATEGORIAS_GASTO[0]);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <Campo rotulo="Descrição">
        <input
          name="descricao"
          autoComplete="off"
          value={descricao}
          onChange={(e) => setDescricao(e.target.value)}
          placeholder="Ex.: Conta de luz"
          className={classeCampo}
        />
      </Campo>

      <div className="grid grid-cols-[1fr_130px] gap-3">
        <Campo rotulo="Categoria">
          <select
            value={categoria}
            onChange={(e) => setCategoria(e.target.value as CategoriaGasto)}
            className={classeCampo}
          >
            {CATEGORIAS_GASTO.map((cat) => (
              <option key={cat} value={cat}>{cat}</option>
            ))}
          </select>
        </Campo>

        <Campo rotulo="Valor (R$)">
          <input
            type="number"
            inputMode="decimal"
            step="0.01"
            min="0"
            value={valor}
            onChange={(e) => setValor(e.target.value)}
            placeholder="0,00"
            className={classeCampo}
          />
        </Campo>
      </div>

      <Botao type="submit" variante="principal" cheio disabled={salvando}>
        {editando ? "Salvar alterações" : "Lançar gasto"}
      </Botao>
    </form>
  );
}
