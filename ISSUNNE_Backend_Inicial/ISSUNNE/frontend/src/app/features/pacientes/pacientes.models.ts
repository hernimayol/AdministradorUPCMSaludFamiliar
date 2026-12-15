import { Rol } from '../../core/auth/auth.models';

/** Los códigos de programa coinciden con los roles que dan acceso a ellos. */
export type CodigoPrograma = Exclude<Rol, 'ADMINISTRADOR'>;

export const PROGRAMAS: readonly CodigoPrograma[] = ['SALUD_FAMILIAR', 'UPCM'];

export interface ProgramaPaciente {
  codigo: CodigoPrograma;
  nombre: string;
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

export interface CrearPaciente {
  nombre: string;
  apellido: string | null;
  dni: string | null;
  dniValidado: boolean;
  fechaNacimiento: string | null;
  sexo: string | null;
  telefono: string | null;
  email: string | null;
  observacionesIdentidad: string | null;
  programas: CodigoPrograma[];
  fechaIngreso: string | null;
}

/** "Apellido, Nombre", o solo el nombre si no hay apellido. */
export function nombreCompleto(p: Pick<Paciente, 'nombre' | 'apellido'>): string {
  return p.apellido ? `${p.apellido}, ${p.nombre}` : p.nombre;
}
