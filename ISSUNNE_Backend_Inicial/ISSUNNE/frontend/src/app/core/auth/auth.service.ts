import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';

import { Rol, Sede, SEDES, Sesion, Usuario } from './auth.models';

const CLAVE_SESION = 'issunne.sesion';

/**
 * Sesión del usuario. Se guarda en sessionStorage: sobrevive a recargar la página,
 * pero se borra al cerrar la pestaña (conviene en PC compartidas).
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly sesion = signal<Sesion | null>(leerSesion());
  readonly usuario = computed(() => this.sesion()?.usuario ?? null);
  /** Sedes cuyos pacientes puede ver. El administrador general ve todas. */
  readonly sedes = computed<readonly Sede[]>(() =>
    this.tieneAlgunRol(['ADMINISTRADOR'])
      ? SEDES
      : SEDES.filter((sede) => this.tieneAlgunRol([sede])),
  );

  /** Token vigente, o null si no hay sesión o ya venció. */
  token(): string | null {
    const sesion = this.sesion();
    return sesion && estaVigente(sesion) ? sesion.token : null;
  }

  tieneAlgunRol(roles: readonly Rol[]): boolean {
    return this.usuario()?.roles.some((rol) => roles.includes(rol)) ?? false;
  }

  iniciarSesion(email: string, password: string): Observable<Sesion> {
    return this.http
      .post<Sesion>('/api/auth/login', { email, password })
      .pipe(tap((sesion) => this.guardar(sesion)));
  }

  /** Vuelve a pedir los datos del usuario, para detectar una sesión revocada por un administrador. */
  actualizarUsuario(): Observable<Usuario> {
    return this.http.get<Usuario>('/api/auth/yo').pipe(
      tap((usuario) => {
        const sesion = this.sesion();
        if (sesion) this.guardar({ ...sesion, usuario });
      }),
    );
  }

  /** La API invalida todas las sesiones del usuario y devuelve una nueva para seguir trabajando. */
  cambiarClave(passwordActual: string, passwordNueva: string): Observable<Sesion> {
    return this.http
      .put<Sesion>('/api/auth/password', { passwordActual, passwordNueva })
      .pipe(tap((sesion) => this.guardar(sesion)));
  }

  cerrarSesion(): void {
    this.borrar();
    void this.router.navigate(['/login']);
  }

  /** La API rechazó el token: vuelve al login y recuerda la página actual. */
  sesionVencida(): void {
    if (!this.sesion()) return;
    this.borrar();
    void this.router.navigate(['/login'], {
      queryParams: { volver: this.router.url, vencida: 1 },
    });
  }

  private guardar(sesion: Sesion): void {
    sessionStorage.setItem(CLAVE_SESION, JSON.stringify(sesion));
    this.sesion.set(sesion);
  }

  private borrar(): void {
    sessionStorage.removeItem(CLAVE_SESION);
    this.sesion.set(null);
  }
}

function estaVigente(sesion: Sesion): boolean {
  return new Date(sesion.expira).getTime() > Date.now();
}

function leerSesion(): Sesion | null {
  try {
    const sesion = JSON.parse(sessionStorage.getItem(CLAVE_SESION) ?? 'null') as Sesion | null;
    return sesion && estaVigente(sesion) ? sesion : null;
  } catch {
    return null;
  }
}
