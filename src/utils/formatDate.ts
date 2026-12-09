export function formatarHoraISO(iso?: string): string {
  if (!iso) return "--:--";

  return new Date(iso).toLocaleTimeString("pt-BR", {
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function formatarDataHoraISO(iso?: string): string {
  if (!iso) return "";

  return new Date(iso).toLocaleString("pt-BR", {
    day: "2-digit",
    month: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function formatarDiaPorExtenso(data: Date): string {
  const semana = data.toLocaleDateString("pt-BR", { weekday: "long" }).replace("-feira", "");
  const diaMes = data.toLocaleDateString("pt-BR", { day: "numeric", month: "long" });
  return `${semana.charAt(0).toUpperCase()}${semana.slice(1)}, ${diaMes}`;
}
