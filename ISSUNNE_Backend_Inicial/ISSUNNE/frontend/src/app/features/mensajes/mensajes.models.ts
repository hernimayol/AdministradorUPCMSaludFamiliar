import { Sede } from '../../core/auth/auth.models';

/** Un mensaje de la conversación de una sede con los administradores generales. */
export interface Mensaje {
  id: number;
  /** En UTC. */
  fecha: string;
  usuarioId: number;
  autor: string;
  /** Lo escribió un administrador general. */
  deGeneral: boolean;
  /** Lo escribió el usuario de la sesión. */
  propio: boolean;
  texto: string;
}

export interface Conversacion {
  sede: Sede;
  nombre: string;
  noLeidos: number;
  ultimo: Mensaje | null;
}

/** Respuesta de GET /api/mensajes. */
export interface Mensajes {
  noLeidos: number;
  /** Primero la del mensaje más reciente. */
  conversaciones: Conversacion[];
}

/** Respuesta de GET /api/mensajes/{sede}. */
export interface ConversacionDetalle {
  sede: Sede;
  nombre: string;
  /** Del más viejo al más nuevo. */
  mensajes: Mensaje[];
  /** Para pedir los anteriores; null si no hay más. */
  anteriores: number | null;
}

export const LARGO_MENSAJE = 2000;

/** "ahora", "hace 5 min", "hace 3 h", "ayer", "hace 4 días" o la fecha. */
export function hace(fecha: string, ahora = new Date()): string {
  const minutos = Math.floor((ahora.getTime() - new Date(fecha).getTime()) / 60_000);
  if (minutos < 1) return 'ahora';
  if (minutos < 60) return `hace ${minutos} min`;
  const horas = Math.floor(minutos / 60);
  if (horas < 24) return `hace ${horas} h`;
  const dias = Math.floor(horas / 24);
  if (dias === 1) return 'ayer';
  if (dias < 7) return `hace ${dias} días`;
  return new Date(fecha).toLocaleDateString('es-AR', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  });
}
