import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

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

/**
 * Exige alguno de los roles. Solo evita mostrar pantallas que no corresponden:
 * el control de permisos real lo hace la API.
 */
export const conRol =
  (...roles: Rol[]): CanActivateFn =>
  () =>
    inject(AuthService).tieneAlgunRol(roles) ? true : inject(Router).createUrlTree(['/']);
