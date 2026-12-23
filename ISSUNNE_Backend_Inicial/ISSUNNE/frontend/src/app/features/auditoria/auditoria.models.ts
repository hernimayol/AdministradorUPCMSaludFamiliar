import { NOMBRES_ROL, Sede } from '../../core/auth/auth.models';

export type Accion =
  | 'ALTA'
  | 'MODIFICACION'
  | 'BAJA'
  | 'CONSULTA'
  | 'BUSQUEDA'
  | 'EXPORTACION'
  /** La API borró los registros que pasaron el plazo en que se guardan. Solo lo ve el administrador general. */
  | 'DEPURACION';

export interface DatoAuditado {
  dato: string;
  /** Null si estaba vacío, o si se acaba de cargar. */
  antes: string | null;
  /** Null si quedó vacío, o si se borró. */
  despues: string | null;
}

export interface RegistroAuditoria {
  id: number;
  /** En UTC. */
  fecha: string;
  /** Null si lo hizo el sistema. */
  usuario: string | null;
  accion: Accion;
  /** "Datos personales", "Atención de UPCM"... */
  que: string;
  /** El paciente, el usuario, la meta o el archivo. */
  sobre: string | null;
  pacienteId: number | null;
  sede: Sede | null;
  datos: DatoAuditado[];
}

export interface PaginaAuditoria {
  registros: RegistroAuditoria[];
  /** Para pedir los anteriores. Null si no hay más. */
  siguiente: number | null;
}

export interface UsuarioAuditoria {
  usuarioId: number;
  nombre: string;
}

/** Qué se puede elegir ver. Sin acciones, muestra todo. */
export const OPCIONES: readonly {
  codigo: string;
  texto: string;
  acciones: Accion[];
  soloGeneral?: boolean;
}[] = [
  {
    codigo: 'cambios',
    texto: 'Cargas, cambios y borrados',
    acciones: ['ALTA', 'MODIFICACION', 'BAJA'],
  },
  { codigo: 'altas', texto: 'Solo cargas', acciones: ['ALTA'] },
  { codigo: 'modificaciones', texto: 'Solo cambios', acciones: ['MODIFICACION'] },
  { codigo: 'bajas', texto: 'Solo borrados', acciones: ['BAJA'] },
  {
    codigo: 'vistas',
    texto: 'Quién vio, buscó o exportó',
    acciones: ['CONSULTA', 'BUSQUEDA', 'EXPORTACION'],
  },
  {
    codigo: 'vencidos',
    texto: 'Borrados de registros vencidos',
    acciones: ['DEPURACION'],
    soloGeneral: true,
  },
  { codigo: 'todo', texto: 'Todo', acciones: [] },
];

export const VERBOS: Record<Accion, { texto: string; clase: string }> = {
  ALTA: { texto: 'Cargó', clase: 'bg-success' },
  MODIFICACION: { texto: 'Modificó', clase: 'bg-primary' },
  BAJA: { texto: 'Borró', clase: 'bg-danger' },
  CONSULTA: { texto: 'Vio', clase: 'bg-secondary' },
  BUSQUEDA: { texto: 'Buscó', clase: 'bg-secondary' },
  EXPORTACION: { texto: 'Exportó', clase: 'bg-warning text-dark' },
  DEPURACION: { texto: 'Borró lo vencido', clase: 'bg-dark' },
};

/** Qué tocó. Al ver una ficha o buscar, no son solo los datos personales. */
export function mostrarQue(r: RegistroAuditoria): string {
  if (r.accion === 'BUSQUEDA') return 'Pacientes';
  if (r.accion === 'EXPORTACION')
    return r.sede ? `Pacientes de ${NOMBRES_ROL[r.sede]}` : 'Pacientes';
  return r.accion === 'CONSULTA' && r.pacienteId !== null ? 'Ficha' : r.que;
}

const FECHA_Y_HORA = new Intl.DateTimeFormat('es-AR', {
  timeZone: 'America/Argentina/Buenos_Aires',
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
});

/** "2026-12-21T13:42:00Z" queda "21/12/2026 10:42". */
export function mostrarFechaYHora(utc: string): string {
  return FECHA_Y_HORA.format(new Date(utc)).replace(',', '');
}
