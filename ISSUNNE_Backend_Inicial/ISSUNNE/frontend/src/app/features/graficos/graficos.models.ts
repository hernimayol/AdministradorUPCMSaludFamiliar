import { Sede } from '../../core/auth/auth.models';
import { ClaseGasto } from '../pacientes/ficha.models';
import { CodigoPrograma } from '../pacientes/pacientes.models';

interface DelMes {
  sede: Sede;
  /** aaaa-mm, o null si no se conoce la fecha. */
  mes: string | null;
}

export interface Indicadores {
  gastos: (DelMes & {
    programa: CodigoPrograma;
    /** El gasto no tiene fecha: se ubicó en el mes en que se registró el paciente. */
    mesDelRegistro: boolean;
    clase: ClaseGasto;
    /** El nombre del estudio o de la atención. */
    estudio: string;
    importe: number;
    cantidad: number;
    sinImporte: number;
  })[];
  atenciones: (DelMes & { programa: CodigoPrograma; atendidas: number; canceladas: number })[];
  cancelaciones: (DelMes & {
    programa: CodigoPrograma;
    tipo: string;
    cantidad: number;
    textos: string[];
  })[];
  /** Según la última medición de cada paciente: no dependen del mes. */
  metas: {
    sede: Sede;
    codigo: string;
    nombre: string;
    objetivo: string;
    cumplen: number;
    noCumplen: number;
    sinMedicion: number;
  }[];
  /** Ingresos por la fecha de ingreso al programa; bajas por la fecha de la baja, solo de quienes siguen de baja. */
  movimientos: (DelMes & { programa: CodigoPrograma; ingresos: number; bajas: number })[];
  /** Por el mes del turno. Sin dato: todavía no se cargó si fue, también los turnos que aún no llegaron. */
  derivaciones: (DelMes & {
    programa: CodigoPrograma;
    profesion: string;
    asistieron: number;
    faltaron: number;
    sinDato: number;
  })[];
}

/** El mes que pasó hace esa cantidad de meses. */
export function mesHace(mes: string, cantidad: number): string {
  const [anio, numero] = mes.split('-').map(Number);
  const total = anio * 12 + numero - 1 - cantidad;
  return `${Math.floor(total / 12)}-${String((total % 12) + 1).padStart(2, '0')}`;
}

/** Todos los meses desde el primero hasta el último, también los que no están en la lista. */
export function mesesEntre(meses: string[]): string[] {
  if (meses.length === 0) return [];
  const ordenados = [...meses].sort();
  const resultado = [ordenados[0]];
  while (resultado.at(-1)! < ordenados.at(-1)!) resultado.push(mesHace(resultado.at(-1)!, -1));
  return resultado;
}

/** "ago" o "Agosto". */
export function nombreDeMes(mes: string, largo: 'short' | 'long'): string {
  const [anio, numero] = mes.split('-').map(Number);
  const nombre = new Date(anio, numero - 1, 1).toLocaleDateString('es-AR', { month: largo });
  return largo === 'short' ? nombre.slice(0, 3) : nombre[0].toUpperCase() + nombre.slice(1);
}
