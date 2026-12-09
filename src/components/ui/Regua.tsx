import { MINUTOS_LIMITE, nivelDoTempo } from "../../utils/tempoPedido";

const COR_PREENCHIDA = {
  normal: "bg-ok",
  aviso: "bg-ambar",
  urgente: "bg-tomate",
} as const;

interface ReguaProps {
  minutos: number;
  grossa?: boolean;
}

export default function Regua({ minutos, grossa = false }: ReguaProps) {
  const preenchidos = Math.min(MINUTOS_LIMITE, Math.floor(minutos));
  const cor = COR_PREENCHIDA[nivelDoTempo(minutos)];

  return (
    <div
      role="img"
      aria-label={`${Math.floor(minutos)} de ${MINUTOS_LIMITE} minutos`}
      className={`grid grid-cols-15 gap-0.5 ${grossa ? "h-2.5" : "h-1.5"}`}
    >
      {Array.from({ length: MINUTOS_LIMITE }, (_, i) => (
        <span key={i} className={`rounded-[1px] ${i < preenchidos ? cor : "bg-linha"}`} />
      ))}
    </div>
  );
}
