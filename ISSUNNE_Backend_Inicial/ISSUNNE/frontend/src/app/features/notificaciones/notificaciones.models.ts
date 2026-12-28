import { Sede } from '../../core/auth/auth.models';

/** Un aviso del sistema. Respuesta de GET /api/notificaciones. */
export interface Notificacion {
  id: number;
  /** En UTC. */
  fecha: string;
  /** Qué la generó, por ejemplo AUDITORIA_DEPURADA. */
  tipo: string;
  titulo: string;
  mensaje: string;
  /** La pantalla donde se ve el detalle, como "/auditoria". */
  enlace: string | null;
  /** Null si es para el administrador general. */
  sede: Sede | null;
  leida: boolean;
}

export interface Notificaciones {
  /** De todas las que ve el usuario, aunque no estén en la lista. */
  noLeidas: number;
  /** Las más nuevas primero, hasta 30. */
  notificaciones: Notificacion[];
}

/** El ícono y el color de cada tipo de aviso. Los trazos son de un ícono de 24 × 24. */
export interface EstiloNotificacion {
  /** Para quien no ve el ícono: "Turno", "HbA1c"... */
  nombre: string;
  /** Una clase de color de Bootstrap: primary, warning, danger... */
  color: 'primary' | 'success' | 'info' | 'warning' | 'danger' | 'secondary';
  trazos: string[];
}

const CALENDARIO = [
  'M5 5h14a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2Z',
  'M16 3v4M8 3v4M3 10h18',
];

const ESTILOS: Record<string, EstiloNotificacion> = {
  TURNO_PROXIMO: { nombre: 'Turno', color: 'primary', trazos: [...CALENDARIO, 'M8 14h3v3H8Z'] },
  SIN_PROXIMO_CONTROL: {
    nombre: 'Próximo control',
    color: 'warning',
    trazos: [...CALENDARIO, 'M10 13.5l4 4M14 13.5l-4 4'],
  },
  HBA1C_VENCIDAS: {
    nombre: 'HbA1c',
    color: 'danger',
    trazos: ['M12 3s6 6.5 6 11a6 6 0 0 1-12 0c0-4.5 6-11 6-11Z', 'M9.5 14.5a2.5 2.5 0 0 0 2.5 2.5'],
  },
  IMPORTACION_CON_ERRORES: {
    nombre: 'Importación',
    color: 'warning',
    trazos: [
      'M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8Z',
      'M14 3v5h5',
      'M12 11v4M12 18h.01',
    ],
  },
  CUENTA_BLOQUEADA: {
    nombre: 'Cuenta',
    color: 'danger',
    trazos: [
      'M6 11h12a1 1 0 0 1 1 1v8a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1v-8a1 1 0 0 1 1-1Z',
      'M8 11V8a4 4 0 0 1 8 0v3',
    ],
  },
  AUDITORIA_DEPURADA: {
    nombre: 'Auditoría',
    color: 'info',
    trazos: ['M3 4h18v4H3Z', 'M5 8v11a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1V8', 'M10 12h4'],
  },
  UN_SOLO_ADMINISTRADOR: {
    nombre: 'Usuarios',
    color: 'secondary',
    trazos: ['M12 3l8 3v6c0 4.5-3.5 8-8 9-4.5-1-8-4.5-8-9V6Z', 'M12 8v5M12 16h.01'],
  },
};

const CAMPANA: EstiloNotificacion = {
  nombre: 'Aviso',
  color: 'primary',
  trazos: ['M6 16V11a6 6 0 0 1 12 0v5l2 2H4Z', 'M10 21h4'],
};

/** Un tipo nuevo, que todavía no tiene el suyo, usa la campana. */
export function estiloDe(tipo: string): EstiloNotificacion {
  return ESTILOS[tipo] ?? CAMPANA;
}
