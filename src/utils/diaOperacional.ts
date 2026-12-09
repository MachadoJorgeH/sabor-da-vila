export const HORA_DE_CORTE = 5;

export function inicioDoDiaOperacional(momento: Date = new Date()): Date {
  const inicio = new Date(momento);
  inicio.setHours(HORA_DE_CORTE, 0, 0, 0);
  if (momento < inicio) inicio.setDate(inicio.getDate() - 1);
  return inicio;
}

export function inicioDoDia(ano: number, mes: number, dia: number): Date {
  return new Date(ano, mes, dia, HORA_DE_CORTE);
}

export function diaOperacionalISO(momento: Date = new Date()): string {
  const inicio = inicioDoDiaOperacional(momento);
  const ano = inicio.getFullYear();
  const mes = String(inicio.getMonth() + 1).padStart(2, "0");
  const dia = String(inicio.getDate()).padStart(2, "0");
  return `${ano}-${mes}-${dia}`;
}
