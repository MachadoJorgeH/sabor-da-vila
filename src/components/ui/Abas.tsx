interface Aba<T extends string> {
  valor: T;
  rotulo: string;
  contagem?: number;
}

interface AbasProps<T extends string> {
  abas: Aba<T>[];
  ativa: T;
  onMudar: (valor: T) => void;
  rotulo: string;
  className?: string;
}

export default function Abas<T extends string>({ abas, ativa, onMudar, rotulo, className = "" }: AbasProps<T>) {
  return (
    <div
      role="group"
      aria-label={rotulo}
      className={`flex gap-5 border-b border-linha overflow-x-auto [scrollbar-width:none] ${className}`}
    >
      {abas.map((aba) => (
        <button
          key={aba.valor}
          type="button"
          aria-pressed={aba.valor === ativa}
          onClick={() => onMudar(aba.valor)}
          className={`shrink-0 -mb-px border-b-2 py-2.5 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-ouro ${
            aba.valor === ativa
              ? "border-tinta text-tinta"
              : "border-transparent text-tinta-suave hover:text-tinta"
          }`}
        >
          {aba.rotulo}
          {aba.contagem !== undefined && <span className="ml-1.5 tabular-nums">{aba.contagem}</span>}
        </button>
      ))}
    </div>
  );
}
