import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { Notificaciones } from './notificaciones.models';

@Injectable({ providedIn: 'root' })
export class NotificacionesService {
  private readonly http = inject(HttpClient);

  listar(): Observable<Notificaciones> {
    return this.http.get<Notificaciones>('/api/notificaciones');
  }

  /** Sin ids, marca todas las que ve el usuario. */
  marcarLeidas(ids?: number[]): Observable<Notificaciones> {
    return this.http.post<Notificaciones>('/api/notificaciones/leidas', { ids: ids ?? null });
  }
}
