import { Sede } from '../../core/auth/auth.models';
import { ClaseGasto } from '../pacientes/ficha.models';
import { CodigoPrograma } from '../pacientes/pacientes.models';

/** Un estudio o una atención de la lista de una sede y un programa. */
export interface TipoGastoSede {
  sede: Sede;
  programa: CodigoPrograma;
  codigo: string;
  nombre: string;
  clase: ClaseGasto;
  /** False: ya no se elige para gastos nuevos, pero los cargados lo conservan. */
  activo: boolean;
}

export const CLASES_GASTO: { clase: ClaseGasto; titulo: string; uno: string }[] = [
  { clase: 'ESTUDIO', titulo: 'Estudios', uno: 'Estudio' },
  { clase: 'ATENCION', titulo: 'Atenciones con profesionales', uno: 'Atención con un profesional' },
];
