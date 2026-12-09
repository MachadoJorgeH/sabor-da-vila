interface ContadorProps {
  nome: string;
  quantidade: number;
  onMenos: () => void;
  onMais: () => void;
}

export default function Contador({ nome, quantidade, onMenos, onMais }: ContadorProps) {
  const classeBotao =
    "h-9 w-9 bg-papel text-lg font-semibold text-tinta transition-colors hover:bg-linha focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ouro";

  return (
    <div className="flex items-center overflow-hidden rounded-md border border-linha">
      <button type="button" onClick={onMenos} aria-label={`Tirar um ${nome}`} className={classeBotao}>
        −
      </button>
      <span className="w-8 text-center font-bold tabular-nums" aria-live="polite">
        {quantidade}
      </span>
      <button type="button" onClick={onMais} aria-label={`Pôr mais um ${nome}`} className={classeBotao}>
        +
      </button>
    </div>
  );
}
