export type AcaoLog = "criar" | "atualizar" | "remover";
export type EntidadeLog = "pedido" | "venda" | "cardapio" | "estoque" | "gasto" | "usuario";

export const LABEL_ENTIDADE: Record<EntidadeLog, string> = {
  pedido: "Pedidos",
  venda: "Vendas",
  cardapio: "Cardápio",
  estoque: "Estoque",
  gasto: "Gastos",
  usuario: "Usuários",
};

export interface LogAuditoria {
  id?: string;
  acao: AcaoLog;
  entidade: EntidadeLog;
  descricao: string;
  usuarioEmail: string;
  criadoEm: string;
}
