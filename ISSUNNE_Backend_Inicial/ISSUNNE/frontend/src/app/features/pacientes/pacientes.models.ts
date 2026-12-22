import { Sede, SEDES } from '../../core/auth/auth.models';

export type CodigoPrograma = 'SALUD_FAMILIAR' | 'UPCM';

export const PROGRAMAS: readonly CodigoPrograma[] = ['SALUD_FAMILIAR', 'UPCM'];

/** Cada programa es un submódulo de Pacientes y de Gráficos, con su parte de la URL. */
export const RUTA_PROGRAMA: Record<CodigoPrograma, string> = {
  UPCM: 'upcm',
  SALUD_FAMILIAR: 'salud-familiar',
};

/** Nombres cortos: los completos no entran en la tabla en un celular. */
export const NOMBRES_PROGRAMA: Record<CodigoPrograma, string> = {
  SALUD_FAMILIAR: 'Salud Familiar',
  UPCM: 'UPCM',
};

export interface ProgramaPaciente {
  codigo: CodigoPrograma;
  nombre: string;
  sede: Sede;
  estado: string;
  fechaIngreso: string | null;
}

export interface Paciente {
  pacienteId: number;
  dni: string | null;
  dniValidado: boolean;
  nombre: string;
  apellido: string | null;
  fechaNacimiento: string | null;
  sexo: string | null;
  telefono: string | null;
  email: string | null;
  programas: ProgramaPaciente[];
}

/** Los datos de la persona, sin importar en qué programa o sede se atiende. */
export interface DatosPersonales {
  nombre: string;
  apellido: string | null;
  dni: string | null;
  dniValidado: boolean;
  fechaNacimiento: string | null;
  sexo: string | null;
  telefono: string | null;
  email: string | null;
  observacionesIdentidad: string | null;
}

export interface CrearPaciente extends DatosPersonales {
  programas: CodigoPrograma[];
  sede: Sede;
  /** Si el DNI validado ya está registrado, agrega a esa persona los programas en la sede. */
  vincularExistente: boolean;
  fechaIngreso: string | null;
}

/** Lo que pasaría al unir dos fichas de la misma persona. */
export interface Union {
  /** Por qué no se pueden unir. Null si se puede. */
  impedimento: string | null;
  distintos: { dato: string; queda: string; seDescarta: string }[];
  programas: ProgramaUnido[];
}

/** Lo que pasa de la ficha que se borra a la que queda. */
export interface ProgramaUnido {
  codigo: CodigoPrograma;
  sede: Sede;
  /** False: la otra ficha no está en ese programa y lo recibe entero. */
  seJunta: boolean;
  atenciones: number;
  gastos: number;
  derivaciones: number;
  /** Ya están en la ficha que queda: no se duplican. */
  repetidos: number;
}

/** Los programas del paciente agrupados por sede. */
export function porSede(p: Paciente): { sede: Sede; programas: ProgramaPaciente[] }[] {
  return SEDES.map((sede) => ({
    sede,
    programas: p.programas.filter((programa) => programa.sede === sede),
  })).filter((grupo) => grupo.programas.length > 0);
}

/** "Apellido, Nombre", o solo el nombre si no hay apellido. */
export function nombreCompleto(p: Pick<Paciente, 'nombre' | 'apellido'>): string {
  return p.apellido ? `${p.apellido}, ${p.nombre}` : p.nombre;
}
