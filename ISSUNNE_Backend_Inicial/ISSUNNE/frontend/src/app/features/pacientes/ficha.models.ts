import { Sede } from '../../core/auth/auth.models';
import { CodigoPrograma, Paciente } from './pacientes.models';

export type Valor = string | number;
/** Por clave de columna. Solo están los datos que se conocen. */
export type Valores = Record<string, Valor>;

/** Cómo mostrar y pedir un dato. La lista viene de la API: es la misma que usan las planillas. */
export interface ColumnaFicha {
  clave: string;
  titulo: string;
  grupo: 'REGISTRO' | 'FACTOR' | 'ASISTENCIA' | 'MEDICION' | 'GASTO';
  tipo: 'TEXTO' | 'ENTERO' | 'DECIMAL' | 'FECHA' | 'SINO' | 'RESPUESTA' | 'FACTOR' | 'IMPORTE';
  opciones: string[];
  minimo: number | null;
  maximo: number | null;
  futura: boolean;
  /** En los gastos, la categoría. */
  codigo: string | null;
}

export interface ColumnasFicha {
  registroUpcm: ColumnaFicha[];
  atencionUpcm: ColumnaFicha[];
  saludFamiliar: ColumnaFicha[];
  gastos: ColumnaFicha[];
}

export interface Atencion {
  id: string;
  /** 1 para la 1ª atención, 2 para la 2ª... Null en los turnos cancelados. */
  orden: number | null;
  fecha: string | null;
  cancelada: boolean;
  valores: Valores;
  imc: number | null;
}

export interface Gasto {
  gastoId: number;
  /** Los importados no tienen: la planilla no la indica. */
  fecha: string | null;
  categoria: string;
  /** En pesos. Null si todavía no se conoce. */
  importe: number | null;
  observaciones: string | null;
}

export interface ProgramaFicha {
  vinculoId: number;
  codigo: CodigoPrograma;
  nombre: string;
  sede: Sede;
  estado: string;
  fechaIngreso: string | null;
  valores: Valores;
  imc: number | null;
  /** Incluye las atenciones anteriores que figuran en la planilla y no están cargadas. */
  vecesAtendido: number;
  atencionesCargadas: number;
  turnosCancelados: number;
  atenciones: Atencion[];
  gastos: Gasto[];
  totalGastos: number;
}

export interface Ficha extends Omit<Paciente, 'programas'> {
  programas: ProgramaFicha[];
}

export type GuardarGasto = Omit<Gasto, 'gastoId'>;

const NOMBRES_GRUPO: Partial<Record<ColumnaFicha['grupo'], string>> = {
  FACTOR: 'Factores de riesgo',
  MEDICION: 'Mediciones y control',
};

export function mostrarDato(columna: ColumnaFicha, valor: Valor): string {
  if (typeof valor === 'number') return mostrarNumero(valor);
  const fecha = columna.tipo === 'FECHA' && /^(\d{4})-(\d{2})-(\d{2})/.exec(valor);
  return fecha ? `${fecha[3]}/${fecha[2]}/${fecha[1]}` : valor;
}

export function mostrarNumero(valor: number): string {
  return valor.toLocaleString('es-AR', { maximumFractionDigits: 2 });
}

export function mostrarPesos(valor: number): string {
  const minimumFractionDigits = Number.isInteger(valor) ? 0 : 2;
  return `$ ${valor.toLocaleString('es-AR', { minimumFractionDigits, maximumFractionDigits: 2 })}`;
}

/** Acepta "12500", "12.500", "12.500,50" y "$ 12500". Null si no es un importe. */
export function leerPesos(texto: string): number | null {
  let limpio = texto.replace(/[$\s]/g, '');
  if (limpio.includes(',') || /^\d{1,3}(\.\d{3})+$/.test(limpio))
    limpio = limpio.replaceAll('.', '').replace(',', '.');
  return /^\d+(\.\d{1,2})?$/.test(limpio) ? Number(limpio) : null;
}

/** Las columnas agrupadas, con un subtítulo para cada grupo. */
export function agrupar(
  columnas: ColumnaFicha[],
): { titulo: string | null; columnas: ColumnaFicha[] }[] {
  const grupos = new Map<string | null, ColumnaFicha[]>();
  for (const columna of columnas) {
    const titulo = NOMBRES_GRUPO[columna.grupo] ?? null;
    grupos.set(titulo, [...(grupos.get(titulo) ?? []), columna]);
  }
  // Primero los que no llevan subtítulo: si no, parecerían parte del grupo anterior.
  return [...grupos]
    .map(([titulo, lista]) => ({ titulo, columnas: lista }))
    .sort((a, b) => Number(a.titulo !== null) - Number(b.titulo !== null));
}
