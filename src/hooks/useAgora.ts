import { useEffect, useState } from "react";

export function useAgora(intervaloMs: number) {
  const [agora, setAgora] = useState(() => new Date());

  useEffect(() => {
    const id = setInterval(() => setAgora(new Date()), intervaloMs);
    return () => clearInterval(id);
  }, [intervaloMs]);

  return agora;
}
