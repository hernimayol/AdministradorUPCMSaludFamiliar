import { Pipe, PipeTransform } from '@angular/core';

/**
 * Muestra como dd/mm/aaaa una fecha sin hora de la API ("2026-12-15T00:00:00").
 * Usa el texto tal cual, sin pasar por Date, para que la zona horaria no la corra un día.
 */
@Pipe({ name: 'fecha' })
export class FechaPipe implements PipeTransform {
  transform(valor: string | null | undefined): string {
    const partes = /^(\d{4})-(\d{2})-(\d{2})/.exec(valor ?? '');
    return partes ? `${partes[3]}/${partes[2]}/${partes[1]}` : '—';
  }
}

/** Fecha de hoy en hora local, con el formato de los campos de fecha (aaaa-mm-dd). */
export function hoy(): string {
  const f = new Date();
  const dosCifras = (n: number) => String(n).padStart(2, '0');
  return `${f.getFullYear()}-${dosCifras(f.getMonth() + 1)}-${dosCifras(f.getDate())}`;
}
