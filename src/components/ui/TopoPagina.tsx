import type { ReactNode } from "react";

interface TopoPaginaProps {
  titulo: string;
  subtitulo?: ReactNode;
  children?: ReactNode;
}

export default function TopoPagina({ titulo, subtitulo, children }: TopoPaginaProps) {
  return (
    <div className="flex flex-wrap items-end justify-between gap-4 mb-5 md:mb-6">
      <div className="min-w-0">
        <h1 className="font-display largura-larga font-extrabold text-[26px] md:text-[32px] leading-none">
          {titulo}
        </h1>
        {subtitulo && <p className="text-tinta-suave mt-1.5">{subtitulo}</p>}
      </div>
      {children && <div className="flex flex-wrap gap-2.5">{children}</div>}
    </div>
  );
}
