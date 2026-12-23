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
