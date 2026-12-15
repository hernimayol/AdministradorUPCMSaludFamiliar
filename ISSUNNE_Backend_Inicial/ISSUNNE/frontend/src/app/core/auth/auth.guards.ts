import { inject } from '@angular/core';
import { CanActivateChildFn, CanActivateFn, Router } from '@angular/router';

import { Rol } from './auth.models';
import { AuthService } from './auth.service';

/** Exige sesión iniciada. */
export const conSesion: CanActivateFn = (_ruta, estado) =>
  inject(AuthService).token()
    ? true
    : inject(Router).createUrlTree(['/login'], { queryParams: { volver: estado.url } });

/** Para el login: si ya hay sesión, va al inicio. */
export const sinSesion: CanActivateFn = () =>
  inject(AuthService).token() ? inject(Router).createUrlTree(['/']) : true;

/** Mientras la contraseña sea provisoria, lleva a cambiarla desde cualquier pantalla. */
export const conClavePropia: CanActivateChildFn = (_ruta, estado) =>
  inject(AuthService).usuario()?.debeCambiarPassword && estado.url !== '/mi-contrasena'
    ? inject(Router).createUrlTree(['/mi-contrasena'])
    : true;

/**
 * Exige alguno de los roles. Solo evita mostrar pantallas que no corresponden:
 * el control de permisos real lo hace la API.
 */
export const conRol =
  (...roles: Rol[]): CanActivateFn =>
  () =>
    inject(AuthService).tieneAlgunRol(roles) ? true : inject(Router).createUrlTree(['/']);
