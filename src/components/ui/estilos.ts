export const classeCampo =
  "w-full rounded-md border border-linha bg-papel px-3 py-2.5 text-base sm:text-[15px] text-tinta placeholder:text-tinta-suave/80 transition-colors focus:bg-cartao focus:border-ouro-forte focus:outline-2 focus:outline-offset-0 focus:outline-ouro";

export const classeCartao = "bg-cartao border border-linha rounded-lg";

export type VarianteBotao = "principal" | "verde" | "secundario" | "perigo" | "texto";

const VARIANTES: Record<VarianteBotao, string> = {
  principal: "bg-ouro text-sobre-ouro hover:bg-ouro-hover",
  verde: "bg-acao text-white hover:bg-acao-hover",
  secundario: "bg-cartao text-tinta border border-linha hover:bg-papel",
  perigo: "bg-tomate text-white hover:brightness-95",
  texto: "text-tinta-suave underline underline-offset-2 hover:text-tinta",
};

interface OpcoesBotao {
  variante?: VarianteBotao;
  cheio?: boolean;
  grande?: boolean;
}

export function classesBotao({ variante = "secundario", cheio = false, grande = false }: OpcoesBotao = {}) {
  const tamanho =
    variante === "texto" ? "text-sm" : grande ? "px-4 py-3.5 text-lg" : "px-4 py-2.5 text-[15px]";

  return `inline-flex items-center justify-center gap-2 rounded-md font-semibold whitespace-nowrap transition-colors focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-ouro disabled:cursor-not-allowed disabled:opacity-50 ${tamanho} ${VARIANTES[variante]} ${cheio ? "w-full" : ""}`;
}
