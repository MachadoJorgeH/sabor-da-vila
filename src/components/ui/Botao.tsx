import type { ButtonHTMLAttributes } from "react";
import { classesBotao } from "./estilos";
import type { VarianteBotao } from "./estilos";

interface BotaoProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variante?: VarianteBotao;
  cheio?: boolean;
  grande?: boolean;
}

export default function Botao({
  variante,
  cheio,
  grande,
  type = "button",
  className = "",
  ...props
}: BotaoProps) {
  return (
    <button type={type} className={`${classesBotao({ variante, cheio, grande })} ${className}`} {...props} />
  );
}
