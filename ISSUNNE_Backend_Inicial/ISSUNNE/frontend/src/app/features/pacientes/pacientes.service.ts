import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { CrearPaciente, DatosPersonales, Paciente } from './pacientes.models';

/** La API devuelve como máximo esta cantidad de pacientes por búsqueda. */
export const MAXIMO_RESULTADOS = 100;

@Injectable({ providedIn: 'root' })
export class PacientesService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  private ultima = { usuarioId: 0, texto: '' };

  /**
   * Última búsqueda del usuario actual, para conservarla al volver del detalle.
   * Queda solo en memoria: en la URL, los DNI quedarían en el historial del navegador.
   */
  get ultimaBusqueda(): string {
    return this.ultima.usuarioId === this.auth.usuario()?.usuarioId ? this.ultima.texto : '';
  }

  /** Busca por DNI si el texto son solo números (con o sin puntos); si no, por nombre o apellido. */
  buscar(texto: string): Observable<Paciente[]> {
    const limpio = texto.trim();
    this.ultima = { usuarioId: this.auth.usuario()?.usuarioId ?? 0, texto: limpio };
    const esDni = /^[\d.\s-]+$/.test(limpio) && /\d/.test(limpio);
    const params: Record<string, string> = limpio ? { [esDni ? 'dni' : 'nombre']: limpio } : {};
    return this.http.get<Paciente[]>('/api/pacientes', { params });
  }

  crear(datos: CrearPaciente): Observable<Paciente> {
    return this.http.post<Paciente>('/api/pacientes', datos);
  }

  /** Reemplaza todos los datos personales. */
  modificar(pacienteId: number, datos: DatosPersonales): Observable<void> {
    return this.http.put<void>(`/api/pacientes/${pacienteId}`, datos);
  }
}
