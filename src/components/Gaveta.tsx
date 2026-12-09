import { useEffect, useRef } from "react";
import type { ReactNode } from "react";

interface GavetaProps {
  aberta: boolean;
  onFechar: () => void;
  titulo: string;
  children: ReactNode;
  rodape?: ReactNode;
}

export default function Gaveta({ aberta, onFechar, titulo, children, rodape }: GavetaProps) {
  const ref = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (aberta && !dialog.open) dialog.showModal();
    else if (!aberta && dialog.open) dialog.close();
  }, [aberta]);

  return (
    <dialog
      ref={ref}
      onClose={onFechar}
      onClick={(e) => {
        if (e.target === ref.current) onFechar();
      }}
      className="m-0 ml-auto h-dvh max-h-none w-full max-w-none sm:max-w-[420px] flex-col border-l border-linha bg-cartao p-0 text-tinta backdrop:bg-black/40 open:flex"
    >
      <header className="flex items-center justify-between px-5 pt-5 pb-3">
        <h2 className="font-display largura-larga font-extrabold text-[22px]">{titulo}</h2>
        <button
          type="button"
          onClick={onFechar}
          className="text-sm text-tinta-suave underline underline-offset-2 hover:text-tinta focus-visible:outline-2 focus-visible:outline-ouro rounded"
        >
          Fechar
        </button>
      </header>
      <div className="flex-1 min-h-0 overflow-y-auto px-5 pb-4">{children}</div>
      {rodape && <footer className="border-t border-linha px-5 pt-3.5 pb-5">{rodape}</footer>}
    </dialog>
  );
}
