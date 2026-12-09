interface Opcao<T extends string> {
  valor: T;
  rotulo: string;
}

interface SegmentoProps<T extends string> {
  opcoes: Opcao<T>[];
  valor: T;
  onMudar: (valor: T) => void;
  rotulo: string;
}

export default function Segmento<T extends string>({ opcoes, valor, onMudar, rotulo }: SegmentoProps<T>) {
  return (
    <div
      role="group"
      aria-label={rotulo}
      className="grid grid-flow-col auto-cols-fr overflow-hidden rounded-md border border-linha"
    >
      {opcoes.map((opcao) => (
        <button
          key={opcao.valor}
          type="button"
          aria-pressed={opcao.valor === valor}
          onClick={() => onMudar(opcao.valor)}
          className={`px-3 py-2.5 text-[15px] font-semibold transition-colors focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ouro ${
            opcao.valor === valor ? "bg-acao text-white" : "bg-papel text-tinta-suave hover:text-tinta"
          }`}
        >
          {opcao.rotulo}
        </button>
      ))}
    </div>
  );
}
