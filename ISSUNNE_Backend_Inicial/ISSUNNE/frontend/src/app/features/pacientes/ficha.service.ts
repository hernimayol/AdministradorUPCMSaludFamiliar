import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  ColumnasFicha,
  Ficha,
  GuardarDerivacion,
  GuardarGasto,
  ProgramaFicha,
} from './ficha.models';

/** Todo lo que guarda o borra devuelve el programa completo, ya actualizado. */
@Injectable({ providedIn: 'root' })
export class FichaService {
  private readonly http = inject(HttpClient);

  obtener(pacienteId: string): Observable<Ficha> {
    return this.http.get<Ficha>(`/api/pacientes/${encodeURIComponent(pacienteId)}/ficha`);
  }

  columnas(): Observable<ColumnasFicha> {
    return this.http.get<ColumnasFicha>('/api/planillas/columnas');
  }

  /** Se envían solo los datos que cambiaron. Uno vacío se borra. */
  guardarRegistro(
    pacienteId: number,
    vinculoId: number,
    valores: Record<string, string>,
  ): Observable<ProgramaFicha> {
    return this.http.put<ProgramaFicha>(`${url(pacienteId, vinculoId)}/registro`, { valores });
  }

  /** Con id null, carga una nueva. */
  guardarAtencion(
    pacienteId: number,
    vinculoId: number,
    id: string | null,
    valores: Record<string, string>,
  ): Observable<ProgramaFicha> {
    const base = `${url(pacienteId, vinculoId)}/atenciones`;
    return id === null
      ? this.http.post<ProgramaFicha>(base, { valores })
      : this.http.put<ProgramaFicha>(`${base}/${id}`, { valores });
  }

  borrarAtencion(pacienteId: number, vinculoId: number, id: string): Observable<ProgramaFicha> {
    return this.http.delete<ProgramaFicha>(`${url(pacienteId, vinculoId)}/atenciones/${id}`);
  }

  /** Con id null, carga uno nuevo. */
  guardarGasto(
    pacienteId: number,
    vinculoId: number,
    id: number | null,
    gasto: GuardarGasto,
  ): Observable<ProgramaFicha> {
    const base = `${url(pacienteId, vinculoId)}/gastos`;
    return id === null
      ? this.http.post<ProgramaFicha>(base, gasto)
      : this.http.put<ProgramaFicha>(`${base}/${id}`, gasto);
  }

  borrarGasto(pacienteId: number, vinculoId: number, id: number): Observable<ProgramaFicha> {
    return this.http.delete<ProgramaFicha>(`${url(pacienteId, vinculoId)}/gastos/${id}`);
  }

  /** Con id null, carga una nueva. */
  guardarDerivacion(
    pacienteId: number,
    vinculoId: number,
    id: number | null,
    derivacion: GuardarDerivacion,
  ): Observable<ProgramaFicha> {
    const base = `${url(pacienteId, vinculoId)}/derivaciones`;
    return id === null
      ? this.http.post<ProgramaFicha>(base, derivacion)
      : this.http.put<ProgramaFicha>(`${base}/${id}`, derivacion);
  }

  borrarDerivacion(pacienteId: number, vinculoId: number, id: number): Observable<ProgramaFicha> {
    return this.http.delete<ProgramaFicha>(`${url(pacienteId, vinculoId)}/derivaciones/${id}`);
  }
}

function url(pacienteId: number, vinculoId: number): string {
  return `/api/pacientes/${pacienteId}/ficha/${vinculoId}`;
}
