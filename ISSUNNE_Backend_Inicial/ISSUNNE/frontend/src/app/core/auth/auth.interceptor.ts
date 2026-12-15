import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { AuthService } from './auth.service';

/** Agrega el token a los pedidos a la API y, si la API responde 401, lleva al login. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  // El token solo viaja a nuestra API, nunca a otros sitios. En el login, un 401 es "contraseña incorrecta".
  if (!req.url.startsWith('/api/') || req.url === '/api/auth/login') return next(req);

  const auth = inject(AuthService);
  const token = auth.token();
  const pedido = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(pedido).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401) auth.sesionVencida();
      return throwError(() => error);
    }),
  );
};
