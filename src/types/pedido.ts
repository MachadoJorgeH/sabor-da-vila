export type StatusPedido = "recebido" | "em_preparo" | "pronto" | "entregue";

export type OrigemPedido = "salao" | "app";

export const LABEL_ORIGEM: Record<OrigemPedido, string> = {
  salao: "Salão",
  app: "App / Delivery",
};

export interface ItemPedido {
  cardapioId: string;
  nome: string;
  precoUnitario: number;
  quantidade: number;
}

export interface Pedido {
  id?: string;
  mesa: string;
  origem: OrigemPedido;
  itens: ItemPedido[];
  observacao?: string;
  status: StatusPedido;
  criadoEm: string;
}

export const LABEL_STATUS: Record<StatusPedido, string> = {
  recebido: "Recebido",
  em_preparo: "Em preparo",
  pronto: "Pronto",
  entregue: "Entregue",
};

export interface AcaoDoStatus {
  rotulo: string;
  variante: "verde" | "principal";
}

export const ACAO_DO_STATUS: Record<StatusPedido, AcaoDoStatus | null> = {
  recebido: { rotulo: "Iniciar preparo", variante: "verde" },
  em_preparo: { rotulo: "Marcar pronto", variante: "verde" },
  pronto: { rotulo: "Entregar", variante: "principal" },
  entregue: null,
};

export function totalPedido(pedido: Pedido): number {
  return pedido.itens.reduce((total, item) => total + item.precoUnitario * item.quantidade, 0);
}
