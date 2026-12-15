import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { Rol, Usuario } from '../../core/auth/auth.models';
import { mensajeDeError } from '../../shared/errores';

export interface CrearUsuario {
  nombre: string;
  email: string;
  password: string;
  roles: Rol[];
}

@Injectable({ providedIn: 'root' })
export class UsuariosService {
  private readonly http = inject(HttpClient);

  listar(): Observable<Usuario[]> {
    return this.http.get<Usuario[]>('/api/usuarios');
  }

  crear(datos: CrearUsuario): Observable<Usuario> {
    return this.http.post<Usuario>('/api/usuarios', datos);
  }

  /** Reemplaza los roles. La API invalida las sesiones abiertas de ese usuario. */
  cambiarRoles(id: number, roles: Rol[]): Observable<Usuario> {
    return this.http.put<Usuario>(`/api/usuarios/${id}/roles`, { roles });
  }

  cambiarEstado(id: number, activo: boolean): Observable<Usuario> {
    return this.http.put<Usuario>(`/api/usuarios/${id}/estado`, { activo });
  }

  /** La API cierra las sesiones de ese usuario y desbloquea la cuenta. No la activa. */
  restablecerClave(id: number, passwordNueva: string): Observable<void> {
    return this.http.put<void>(`/api/usuarios/${id}/password`, { passwordNueva });
  }
}

/** Los detalles de Identity llegan en inglés: se traducen los que puede provocar el formulario. */
export function mensajeDeErrorDeUsuario(e: HttpErrorResponse): string {
  const detalles: string[] = Array.isArray(e.error?.errores) ? e.error.errores : [];
  if (detalles.some((d) => d.includes('already taken')))
    return 'Ya existe un usuario con ese email.';
  if (detalles.some((d) => d.startsWith('Passwords must')))
    return 'La contraseña no cumple los requisitos.';
  return mensajeDeError(e);
}
