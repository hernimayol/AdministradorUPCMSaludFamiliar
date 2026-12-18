export function mostrarNumero(valor: number): string {
  return valor.toLocaleString('es-AR', { maximumFractionDigits: 2 });
}

export function mostrarPesos(valor: number): string {
  const minimumFractionDigits = Number.isInteger(valor) ? 0 : 2;
  return `$ ${valor.toLocaleString('es-AR', { minimumFractionDigits, maximumFractionDigits: 2 })}`;
}
