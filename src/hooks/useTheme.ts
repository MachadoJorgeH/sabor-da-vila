import { useEffect, useState } from "react";

type Tema = "light" | "dark";

const CHAVE = "tema";

export function temaSalvo(): Tema {
  return localStorage.getItem(CHAVE) === "dark" ? "dark" : "light";
}

export function useTheme() {
  const [tema, setTema] = useState<Tema>(temaSalvo);

  useEffect(() => {
    document.documentElement.classList.toggle("dark", tema === "dark");
    localStorage.setItem(CHAVE, tema);
  }, [tema]);

  function alternar() {
    setTema((atual) => (atual === "light" ? "dark" : "light"));
  }

  return { tema, alternar };
}
