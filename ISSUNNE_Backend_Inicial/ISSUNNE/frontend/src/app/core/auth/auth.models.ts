export type Rol = 'ADMINISTRADOR' | 'SALUD_FAMILIAR' | 'UPCM';

export const NOMBRES_ROL: Record<Rol, string> = {
  ADMINISTRADOR: 'Administrador',
  SALUD_FAMILIAR: 'Salud Familiar',
  UPCM: 'UPCM',
};

export interface Usuario {
  usuarioId: number;
  nombre: string;
  email: string;
  activo: boolean;
  /** Su contraseña la puso un administrador: hasta que la cambie, la API no le permite nada más. */
  debeCambiarPassword: boolean;
  roles: Rol[];
}

/** Respuesta de POST /api/auth/login. También es lo que se guarda como sesión. */
export interface Sesion {
  token: string;
  /** Fecha y hora de vencimiento del token (ISO 8601, UTC). */
  expira: string;
  usuario: Usuario;
}
