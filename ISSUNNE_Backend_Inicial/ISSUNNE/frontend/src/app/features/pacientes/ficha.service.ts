import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  ColumnasFicha,
  Ficha,
  GuardarDerivacion,
  GuardarFamiliares,
  GuardarGasto,
  GuardarMetaHbA1c,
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

  /** Reemplaza la respuesta y la lista entera. Solo en Salud Familiar. */
  guardarFamiliares(
    pacienteId: number,
    vinculoId: number,
    familiares: GuardarFamiliares,
  ): Observable<ProgramaFicha> {
    return this.http.put<ProgramaFicha>(`${url(pacienteId, vinculoId)}/familiares`, familiares);
  }

  /** Solo en UPCM. Con valor null, vuelve a valer la meta de la sede. */
  guardarMetaHbA1c(
    pacienteId: number,
    vinculoId: number,
    meta: GuardarMetaHbA1c,
  ): Observable<ProgramaFicha> {
    return this.http.put<ProgramaFicha>(`${url(pacienteId, vinculoId)}/meta-hba1c`, meta);
  }

  /** También corrige la fecha o el motivo de una baja. */
  darDeBaja(
    pacienteId: number,
    vinculoId: number,
    baja: { fecha: string; motivo: string },
  ): Observable<ProgramaFicha> {
    return this.http.put<ProgramaFicha>(`${url(pacienteId, vinculoId)}/baja`, baja);
  }

  reactivar(pacienteId: number, vinculoId: number): Observable<ProgramaFicha> {
    return this.http.delete<ProgramaFicha>(`${url(pacienteId, vinculoId)}/baja`);
  }
}

function url(pacienteId: number, vinculoId: number): string {
  return `/api/pacientes/${pacienteId}/ficha/${vinculoId}`;
}
