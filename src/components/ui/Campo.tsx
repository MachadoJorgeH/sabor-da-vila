import type { ReactNode } from "react";

interface CampoProps {
  rotulo: string;
  children: ReactNode;
  className?: string;
}

export default function Campo({ rotulo, children, className = "" }: CampoProps) {
  return (
    <label className={`block ${className}`}>
      <span className="block text-[13.5px] font-semibold mb-1.5">{rotulo}</span>
      {children}
    </label>
  );
}
