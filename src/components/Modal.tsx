import { useEffect, useRef } from "react";
import type { ReactNode } from "react";
import { X } from "lucide-react";

interface ModalProps {
  aberto: boolean;
  onFechar: () => void;
  titulo: string;
  children: ReactNode;
}

export default function Modal({ aberto, onFechar, titulo, children }: ModalProps) {
  const ref = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (aberto && !dialog.open) dialog.showModal();
    else if (!aberto && dialog.open) dialog.close();
  }, [aberto]);

  return (
    <dialog
      ref={ref}
      onClose={onFechar}
      onClick={(e) => {
        if (e.target === ref.current) onFechar();
      }}
      className="m-auto w-[calc(100%-2rem)] max-w-md rounded-lg border border-linha bg-cartao text-tinta shadow-xl backdrop:bg-black/50"
    >
      <div className="flex items-center justify-between px-5 pt-5 pb-3">
        <h2 className="font-display largura-larga font-extrabold text-xl">{titulo}</h2>
        <button
          type="button"
          onClick={onFechar}
          aria-label="Fechar"
          className="p-2 -m-2 rounded-md text-tinta-suave hover:text-tinta hover:bg-papel transition-colors focus-visible:outline-2 focus-visible:outline-ouro"
        >
          <X size={18} />
        </button>
      </div>
      <div className="px-5 pb-5">{children}</div>
    </dialog>
  );
}
