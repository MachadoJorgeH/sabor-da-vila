import type { ReactNode } from "react";
import Modal from "./Modal";
import Botao from "./ui/Botao";

interface ConfirmarExclusaoProps {
  aberto: boolean;
  titulo: string;
  children: ReactNode;
  ocupado: boolean;
  rotuloConfirmar?: string;
  onCancelar: () => void;
  onConfirmar: () => void;
}

export default function ConfirmarExclusao({
  aberto,
  titulo,
  children,
  ocupado,
  rotuloConfirmar = "Excluir",
  onCancelar,
  onConfirmar,
}: ConfirmarExclusaoProps) {
  return (
    <Modal aberto={aberto} onFechar={onCancelar} titulo={titulo}>
      <div className="text-[15px]">{children}</div>
      <div className="flex justify-end gap-2 mt-6">
        <Botao onClick={onCancelar}>Cancelar</Botao>
        <Botao variante="perigo" onClick={onConfirmar} disabled={ocupado}>
          {rotuloConfirmar}
        </Botao>
      </div>
    </Modal>
  );
}
