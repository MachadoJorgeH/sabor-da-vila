import { useState } from "react";
import type { ItemEstoque } from "../types/estoque";
import Botao from "./ui/Botao";
import Campo from "./ui/Campo";
import { classeCampo } from "./ui/estilos";

const UNIDADES = ["un", "kg", "g", "L", "ml"];

interface EstoqueFormProps {
  salvando: boolean;
  onSubmit: (dados: Omit<ItemEstoque, "id">) => void | Promise<void>;
}

export default function EstoqueForm({ salvando, onSubmit }: EstoqueFormProps) {
  const [nome, setNome] = useState("");
  const [quantidade, setQuantidade] = useState("");
  const [unidade, setUnidade] = useState("un");
  const [custo, setCusto] = useState("");

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!nome.trim() || !quantidade || !custo) return;
    await onSubmit({ nome: nome.trim(), quantidade: Number(quantidade), unidade, custo: Number(custo) });
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <Campo rotulo="Produto">
        <input
          name="produto"
          autoComplete="off"
          value={nome}
          onChange={(e) => setNome(e.target.value)}
          placeholder="Ex.: Farinha de trigo"
          className={classeCampo}
        />
      </Campo>

      <div className="grid grid-cols-[1fr_96px] gap-3">
        <Campo rotulo="Quantidade">
          <input
            type="number"
            inputMode="decimal"
            step="any"
            min="0"
            value={quantidade}
            onChange={(e) => setQuantidade(e.target.value)}
            placeholder="0"
            className={classeCampo}
          />
        </Campo>
        <Campo rotulo="Unidade">
          <select value={unidade} onChange={(e) => setUnidade(e.target.value)} className={classeCampo}>
            {UNIDADES.map((u) => (
              <option key={u} value={u}>{u}</option>
            ))}
          </select>
        </Campo>
      </div>

      <Campo rotulo="Quanto custou (R$)">
        <input
          type="number"
          inputMode="decimal"
          step="0.01"
          min="0"
          value={custo}
          onChange={(e) => setCusto(e.target.value)}
          placeholder="0,00"
          className={classeCampo}
        />
      </Campo>

      <Botao type="submit" variante="principal" cheio disabled={salvando}>
        Adicionar ao estoque
      </Botao>
    </form>
  );
}
