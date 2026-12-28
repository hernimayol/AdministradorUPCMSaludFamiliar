import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

import { Sede } from '../../core/auth/auth.models';
import { ConversacionDetalle, Mensaje, Mensajes } from './mensajes.models';

/**
 * Los mensajes internos. Guarda el resumen de las conversaciones para que la barra superior se actualice cuando se
 * lee o se escribe desde la pantalla de mensajes.
 */
@Injectable({ providedIn: 'root' })
export class MensajesService {
  private readonly http = inject(HttpClient);

  readonly resumen = signal<Mensajes | null>(null);

  listar(): Observable<Mensajes> {
    return this.http.get<Mensajes>('/api/mensajes').pipe(tap((m) => this.resumen.set(m)));
  }

  /** Sin antesDe, la API la da por leída. */
  ver(sede: Sede, antesDe?: number): Observable<ConversacionDetalle> {
    const params: Record<string, string> = antesDe ? { antesDe: String(antesDe) } : {};
    return this.http.get<ConversacionDetalle>(`/api/mensajes/${sede}`, { params });
  }

  enviar(sede: Sede, texto: string): Observable<Mensaje> {
    return this.http.post<Mensaje>(`/api/mensajes/${sede}`, { texto });
  }
}
