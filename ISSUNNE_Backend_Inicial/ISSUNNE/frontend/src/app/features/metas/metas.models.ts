import { Sede } from '../../core/auth/auth.models';

/** Un valor que se puede cambiar. */
export interface Limite {
  codigo: string;
  titulo: string;
  valor: number;
  minimo: number;
  maximo: number;
  /** No admite decimales. */
  entero: boolean;
}

export interface Meta {
  codigo: string;
  nombre: string;
  unidad: string;
  /** True: hay que llegar al valor ("al menos"). False: hay que estar por debajo ("menor a"). */
  esMinimo: boolean;
  /** "menor a 130/80 mmHg". */
  objetivo: string;
  /** La presión tiene dos. */
  limites: Limite[];
}

export interface MetasDeSede {
  sede: Sede;
  metas: Meta[];
}

/** Lee lo escrito en un campo. Devuelve el número, o qué hay que corregir. */
export function leerLimite(texto: string, limite: Limite): number | string {
  const limpio = texto.trim();
  if (!limpio) return 'Indicá un número.';
  // "1.500" no se toma como 1,5: es más probable que el punto sea de miles.
  if (!/^\d+([.,]\d{1,2})?$/.test(limpio)) return 'Escribí solo el número, sin puntos de miles.';
  const valor = Number(limpio.replace(',', '.'));
  if (limite.entero && !Number.isInteger(valor)) return 'Tiene que ser un número entero.';
  if (valor < limite.minimo || valor > limite.maximo)
    return `Tiene que estar entre ${limite.minimo} y ${limite.maximo}.`;
  return valor;
}
