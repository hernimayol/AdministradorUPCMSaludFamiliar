import { Sede } from '../../core/auth/auth.models';

/** La API rechaza archivos más grandes. */
export const MAXIMO_MB = 10;

export type EstadoImportacion = 'PENDIENTE' | 'CONFIRMADA' | 'CANCELADA';
export type EstadoFila = 'ACEPTADA' | 'OBSERVADA' | 'RECHAZADA';
export type AccionFila = 'ALTA' | 'VINCULO' | 'ACTUALIZACION' | 'SIN_CAMBIOS';

export interface ResumenImportacion {
  importacionId: number;
  nombreArchivo: string;
  sede: Sede;
  /** ISO 8601, UTC. */
  fecha: string;
  estado: EstadoImportacion;
  totalFilas: number;
  filasAceptadas: number;
  filasObservadas: number;
}

export interface Columna {
  clave: string;
  titulo: string;
  opciones: string[];
}

export interface Hoja {
  nombre: string;
  filas: number;
  columnas: Columna[];
  columnasIgnoradas: string[];
}

export interface Mensaje {
  columna: string | null;
  texto: string;
  /** True: impide cargar la fila. False: solo informa. */
  error: boolean;
}

export interface Fila {
  filaId: number;
  hoja: string;
  numero: number;
  estado: EstadoFila;
  accion: AccionFila | null;
  valores: Record<string, string>;
  corregidas: string[];
  mensajes: Mensaje[];
  pacienteId: number | null;
}

export interface Importacion {
  resumen: ResumenImportacion;
  hojas: Hoja[];
  hojasIgnoradas: { nombre: string; motivo: string }[];
  filas: Fila[];
}

export const NOMBRES_ESTADO: Record<EstadoImportacion, string> = {
  PENDIENTE: 'Para revisar',
  CONFIRMADA: 'Cargada',
  CANCELADA: 'Cancelada',
};

export const NOMBRES_ACCION: Record<AccionFila, string> = {
  ALTA: 'Paciente nuevo',
  VINCULO: 'Se suma al programa',
  ACTUALIZACION: 'Completa datos',
  SIN_CAMBIOS: 'Ya estaba cargada',
};

/** Las fechas de Excel llegan como aaaa-mm-dd. Se muestran como dd/mm/aaaa, que la API también acepta. */
export function mostrarValor(valor: string | undefined): string {
  const fecha = /^(\d{4})-(\d{2})-(\d{2})$/.exec(valor ?? '');
  return fecha ? `${fecha[3]}/${fecha[2]}/${fecha[1]}` : (valor ?? '');
}

export function personaDe({ valores: v }: Fila): string {
  const nombre = [v['apellido'], v['nombre']].filter(Boolean).join(', ');
  return nombre || v['nombreCompleto'] || 'Sin nombre';
}
