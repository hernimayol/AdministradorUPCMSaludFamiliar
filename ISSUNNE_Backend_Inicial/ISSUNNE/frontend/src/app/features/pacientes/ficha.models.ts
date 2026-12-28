import { Sede } from '../../core/auth/auth.models';
import { mostrarNumero } from '../../shared/numeros';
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
  /** Solo en la pantalla: las opciones separadas en grupos, con un título cada uno. */
  gruposDeOpciones?: { titulo: string; opciones: string[] }[];
}

export interface ColumnasFicha {
  registroUpcm: ColumnaFicha[];
  atencionUpcm: ColumnaFicha[];
  saludFamiliar: ColumnaFicha[];
  gastos: ColumnaFicha[];
  atencionSaludFamiliar: ColumnaFicha[];
}

export interface Atencion {
  /** "A" o "S" y un número en UPCM; "F" y un número en Salud Familiar. */
  id: string;
  /** 1 para la 1ª atención, 2 para la 2ª... Null en los turnos cancelados. */
  orden: number | null;
  fecha: string | null;
  cancelada: boolean;
  valores: Valores;
  imc: number | null;
}

export type ClaseGasto = 'ESTUDIO' | 'ATENCION';

/** Un estudio o una atención con un profesional, de los que tiene la sede para ese programa. */
export interface TipoGasto {
  codigo: string;
  nombre: string;
  clase: ClaseGasto;
  /** False: ya no se elige para gastos nuevos. Figura solo si algún gasto del paciente lo tiene. */
  activo: boolean;
}

export interface Gasto {
  gastoId: number;
  /** Los importados no tienen: la planilla no la indica. */
  fecha: string | null;
  /** El código del estudio o la atención. */
  categoria: string;
  /** En pesos. Null si todavía no se conoce. */
  importe: number | null;
  observaciones: string | null;
  /** "Laboratorio", "Cardiología"... */
  nombre: string;
  clase: ClaseGasto;
}

/** Un turno con otro profesional o programa. */
export interface Derivacion {
  derivacionId: number;
  /** "Nutrición", "UPCM"... Es texto libre. */
  profesion: string;
  fechaTurno: string;
  /** Null: todavía no se sabe. */
  asistio: boolean | null;
}

/** El paciente dejó el programa en esa sede. */
export interface BajaPrograma {
  fecha: string | null;
  motivo: string | null;
}

/** Cómo está el paciente respecto de una meta, según su última medición. */
export interface MetaPaciente {
  codigo: string;
  nombre: string;
  /** "menor a 70 mg/dL". */
  objetivo: string;
  /** "69,5 mg/dL". Null si nunca se midió. */
  medido: string | null;
  fecha: string | null;
  /** Todavía no se midió en ningún control: es el dato con el que ingresó. */
  alIngreso: boolean;
  cumple: boolean | null;
  /** El objetivo es la meta propia del paciente y no la de la sede (solo en la HbA1c). */
  propia: boolean;
}

/**
 * AL_DIA; PROXIMA: vence en los próximos 30 días; VENCIDA; SIN_DATO: tiene DM2 y nunca se midió, o la última no
 * tiene fecha; NO_CORRESPONDE: está de baja, no tiene DM2, o no se respondió si tiene DM2 y nunca se midió.
 */
export type EstadoHbA1c = 'AL_DIA' | 'PROXIMA' | 'VENCIDA' | 'SIN_DATO' | 'NO_CORRESPONDE';

export const ESTADOS_HBA1C: Record<EstadoHbA1c, { texto: string; clase: string }> = {
  VENCIDA: { texto: 'Vencida', clase: 'bg-danger' },
  PROXIMA: { texto: 'Vence pronto', clase: 'bg-warning text-dark' },
  AL_DIA: { texto: 'Al día', clase: 'bg-success' },
  SIN_DATO: { texto: 'Sin dato', clase: 'bg-secondary' },
  NO_CORRESPONDE: { texto: 'No corresponde', clase: 'bg-light text-dark border' },
};

/** La HbA1c de un paciente de UPCM: contra qué meta se compara y cuándo toca repetirla. */
export interface ControlHbA1c {
  /** La que vale: la propia o, si no tiene, la de la sede. En %. */
  meta: number;
  metaSede: number;
  propia: boolean;
  /** Por qué tiene meta propia. */
  motivo: string | null;
  /** La última, de un control o la del ingreso. Null si nunca se midió. */
  ultima: number | null;
  fecha: string | null;
  alIngreso: boolean;
  enMeta: boolean | null;
  /** 3 si no está en meta, 6 si está. */
  cadaMeses: number | null;
  proxima: string | null;
  estado: EstadoHbA1c;
}

/** Con valor null se borra la meta propia y vuelve a valer la de la sede. */
export interface GuardarMetaHbA1c {
  valor: number | null;
  motivo: string | null;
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
  /** Solo en UPCM. */
  metas: MetaPaciente[];
  derivaciones: Derivacion[];
  /** Null si está activo. */
  baja: BajaPrograma | null;
  /** Los estudios y las atenciones que se pueden elegir al cargar un gasto. */
  tiposDeGasto: TipoGasto[];
  /** Solo en Salud Familiar. */
  familiares: Familiares | null;
  /** Solo en UPCM. */
  hbA1c: ControlHbA1c | null;
}

/** Familiares del paciente que también son afiliados de ISSUNNE. */
export interface Familiares {
  /** Null: todavía no se preguntó. */
  posee: boolean | null;
  lista: Familiar[];
}

export interface Familiar {
  familiarId: number;
  nombreCompleto: string;
  /** Solo los números. */
  dni: string;
}

export interface GuardarFamiliares {
  posee: boolean | null;
  lista: { nombreCompleto: string; dni: string }[];
}

export interface Ficha extends Omit<Paciente, 'programas'> {
  /** Por ejemplo, si hay dudas sobre el DNI. */
  observacionesIdentidad: string | null;
  programas: ProgramaFicha[];
}

export type GuardarGasto = Omit<Gasto, 'gastoId' | 'nombre' | 'clase'>;
export type GuardarDerivacion = Omit<Derivacion, 'derivacionId'>;

const NOMBRES_GRUPO: Partial<Record<ColumnaFicha['grupo'], string>> = {
  FACTOR: 'Factores de riesgo',
  MEDICION: 'Mediciones y control',
};

export function mostrarDato(columna: ColumnaFicha, valor: Valor): string {
  if (typeof valor === 'number') return mostrarNumero(valor);
  const fecha = columna.tipo === 'FECHA' && /^(\d{4})-(\d{2})-(\d{2})/.exec(valor);
  return fecha ? `${fecha[3]}/${fecha[2]}/${fecha[1]}` : valor;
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
