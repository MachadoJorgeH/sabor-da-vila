import { useEffect, useRef, useState } from "react";
import { UtensilsCrossed } from "lucide-react";
import Botao from "./ui/Botao";
import Campo from "./ui/Campo";
import { classeCampo } from "./ui/estilos";
import { CATEGORIAS_CARDAPIO } from "../types/cardapio";
import type { ItemCardapio, CategoriaCardapio, FotoAcao } from "../types/cardapio";

const TAMANHO_MAX = 5 * 1024 * 1024;
const TIPOS_ACEITOS = ["image/jpeg", "image/png", "image/webp"];

interface ItemCardapioFormProps {
  inicial?: ItemCardapio;
  salvando: boolean;
  onSubmit: (dados: Omit<ItemCardapio, "id">, foto: FotoAcao) => void | Promise<void>;
}

export default function ItemCardapioForm({ inicial, salvando, onSubmit }: ItemCardapioFormProps) {
  const editando = inicial !== undefined;
  const [nome, setNome] = useState(inicial?.nome ?? "");
  const [preco, setPreco] = useState(inicial ? String(inicial.preco) : "");
  const [categoria, setCategoria] = useState<CategoriaCardapio>(
    inicial?.categoria ?? CATEGORIAS_CARDAPIO[0],
  );

  const [arquivo, setArquivo] = useState<File | null>(null);
  const [preview, setPreview] = useState<string | null>(null);
  const [removida, setRemovida] = useState(false);
  const [erroFoto, setErroFoto] = useState<string | null>(null);
  const inputFileRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    return () => {
      if (preview) URL.revokeObjectURL(preview);
    };
  }, [preview]);

  const fotoAtual = inicial?.foto;
  const imagemMostrada = preview ?? (removida ? null : fotoAtual ?? null);

  function handleEscolherArquivo(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;

    if (!TIPOS_ACEITOS.includes(file.type)) {
      setErroFoto("Formato inválido. Use JPG, PNG ou WEBP.");
      return;
    }
    if (file.size > TAMANHO_MAX) {
      setErroFoto("Imagem muito grande (máximo 5 MB).");
      return;
    }

    if (preview) URL.revokeObjectURL(preview);
    setArquivo(file);
    setPreview(URL.createObjectURL(file));
    setRemovida(false);
    setErroFoto(null);
  }

  function handleRemoverFoto() {
    if (preview) URL.revokeObjectURL(preview);
    setArquivo(null);
    setPreview(null);
    setErroFoto(null);
    if (fotoAtual) setRemovida(true);
  }

  function resolverFotoAcao(): FotoAcao {
    if (arquivo) return { tipo: "nova", arquivo };
    if (removida && fotoAtual) return { tipo: "remover" };
    return { tipo: "manter" };
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!nome || !preco) return;

    await onSubmit({ nome, preco: Number(preco), categoria }, resolverFotoAcao());

    if (!editando) {
      setNome("");
      setPreco("");
      setCategoria(CATEGORIAS_CARDAPIO[0]);
      if (preview) URL.revokeObjectURL(preview);
      setArquivo(null);
      setPreview(null);
      setRemovida(false);
      setErroFoto(null);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <Campo rotulo="Nome do item">
        <input
          name="item"
          autoComplete="off"
          value={nome}
          onChange={(e) => setNome(e.target.value)}
          placeholder="Ex.: X-Salada"
          className={classeCampo}
        />
      </Campo>

      <div className="grid grid-cols-2 gap-3">
        <Campo rotulo="Categoria">
          <select
            value={categoria}
            onChange={(e) => setCategoria(e.target.value as CategoriaCardapio)}
            className={classeCampo}
          >
            {CATEGORIAS_CARDAPIO.map((cat) => (
              <option key={cat} value={cat}>{cat}</option>
            ))}
          </select>
        </Campo>

        <Campo rotulo="Preço (R$)">
          <input
            type="number"
            inputMode="decimal"
            step="0.01"
            min="0"
            value={preco}
            onChange={(e) => setPreco(e.target.value)}
            placeholder="0,00"
            className={classeCampo}
          />
        </Campo>
      </div>

      <div>
        <span className="mb-1.5 block text-[13.5px] font-semibold">Foto</span>
        <div className="flex items-center gap-4">
          <div className="flex h-20 w-20 shrink-0 items-center justify-center overflow-hidden rounded-md border border-linha bg-papel">
            {imagemMostrada ? (
              <img src={imagemMostrada} alt="Prévia do item" className="h-full w-full object-cover" />
            ) : (
              <UtensilsCrossed size={22} className="text-tinta-suave" />
            )}
          </div>

          <div className="flex flex-col items-start gap-2">
            <input
              ref={inputFileRef}
              type="file"
              accept="image/jpeg,image/png,image/webp"
              onChange={handleEscolherArquivo}
              className="hidden"
            />
            <Botao onClick={() => inputFileRef.current?.click()}>
              {imagemMostrada ? "Trocar foto" : "Escolher foto"}
            </Botao>
            {imagemMostrada && (
              <Botao variante="texto" onClick={handleRemoverFoto}>
                Tirar foto
              </Botao>
            )}
          </div>
        </div>
        {erroFoto && <p className="mt-2 text-sm text-tomate">{erroFoto}</p>}
      </div>

      <Botao type="submit" variante="principal" cheio disabled={salvando}>
        {editando ? "Salvar alterações" : "Adicionar ao cardápio"}
      </Botao>
    </form>
  );
}
