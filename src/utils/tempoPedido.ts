export const MINUTOS_AVISO = 8;
export const MINUTOS_LIMITE = 15;

export type NivelTempo = "normal" | "aviso" | "urgente";

export function minutosDesde(iso: string | undefined, agora: Date): number {
  if (!iso) return 0;
  return Math.max(0, (agora.getTime() - new Date(iso).getTime()) / 60000);
}

export function nivelDoTempo(minutos: number): NivelTempo {
  if (minutos >= MINUTOS_LIMITE) return "urgente";
  if (minutos >= MINUTOS_AVISO) return "aviso";
  return "normal";
}

export function textoHaQuanto(minutos: number): string {
  const inteiros = Math.floor(minutos);
  if (inteiros < 1) return "agora";
  if (inteiros < 60) return `há ${inteiros} min`;
  const horas = Math.floor(inteiros / 60);
  const resto = String(inteiros % 60).padStart(2, "0");
  return `há ${horas} h ${resto}`;
}

export function formatarCronometro(minutos: number): string {
  const totalSegundos = Math.floor(minutos * 60);
  const min = Math.floor(totalSegundos / 60);
  const seg = totalSegundos % 60;
  return `${String(min).padStart(2, "0")}:${String(seg).padStart(2, "0")}`;
}
