import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import {
  CodigoPrograma,
  CrearPaciente,
  DatosPersonales,
  Paciente,
  Union,
} from './pacientes.models';

/** La API devuelve como máximo esta cantidad de pacientes por búsqueda. */
export const MAXIMO_RESULTADOS = 100;

@Injectable({ providedIn: 'root' })
export class PacientesService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  private ultimas = { usuarioId: 0, textos: {} as Partial<Record<CodigoPrograma, string>> };

  /**
   * Última búsqueda del usuario actual en cada programa, para conservarla al volver del detalle.
   * Queda solo en memoria: en la URL, los DNI quedarían en el historial del navegador.
   */
  ultimaBusqueda(programa: CodigoPrograma): string {
    return this.ultimas.usuarioId === this.auth.usuario()?.usuarioId
      ? (this.ultimas.textos[programa] ?? '')
      : '';
  }

  /**
   * Busca por DNI si el texto son solo números (con o sin puntos); si no, por nombre o apellido.
   * Con un programa, trae solo los pacientes de ese programa y recuerda la búsqueda.
   */
  buscar(texto: string, programa?: CodigoPrograma): Observable<Paciente[]> {
    const limpio = texto.trim();
    if (programa) {
      const usuarioId = this.auth.usuario()?.usuarioId ?? 0;
      const textos = this.ultimas.usuarioId === usuarioId ? this.ultimas.textos : {};
      this.ultimas = { usuarioId, textos: { ...textos, [programa]: limpio } };
    }
    const esDni = /^[\d.\s-]+$/.test(limpio) && /\d/.test(limpio);
    const params: Record<string, string> = limpio ? { [esDni ? 'dni' : 'nombre']: limpio } : {};
    if (programa) params['programa'] = programa;
    return this.http.get<Paciente[]>('/api/pacientes', { params });
  }

  crear(datos: CrearPaciente): Observable<Paciente> {
    return this.http.post<Paciente>('/api/pacientes', datos);
  }

  /** Reemplaza todos los datos personales. */
  modificar(pacienteId: number, datos: DatosPersonales): Observable<void> {
    return this.http.put<void>(`/api/pacientes/${pacienteId}`, datos);
  }

  /** Qué pasaría al unir dos fichas. No cambia nada. */
  revisarUnion(quedaId: number, otraId: number): Observable<Union> {
    return this.http.get<Union>(`/api/pacientes/${quedaId}/unir/${otraId}`);
  }

  /** Pasa todo a la primera y borra la otra. No se puede deshacer. */
  unir(quedaId: number, otraId: number): Observable<void> {
    return this.http.post<void>(`/api/pacientes/${quedaId}/unir/${otraId}`, null);
  }
}
