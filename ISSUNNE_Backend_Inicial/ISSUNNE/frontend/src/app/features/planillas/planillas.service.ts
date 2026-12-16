import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, tap } from 'rxjs';

import { Sede } from '../../core/auth/auth.models';
import { hoy } from '../../shared/fechas';
import { Importacion, ResumenImportacion } from './planillas.models';

@Injectable({ providedIn: 'root' })
export class PlanillasService {
  private readonly http = inject(HttpClient);

  listar(): Observable<ResumenImportacion[]> {
    return this.http.get<ResumenImportacion[]>('/api/importaciones');
  }

  obtener(id: string): Observable<Importacion> {
    return this.http.get<Importacion>(`/api/importaciones/${encodeURIComponent(id)}`);
  }

  /** Revisa el archivo, sin cargar todavía ningún paciente. */
  subir(archivo: File, sede: Sede): Observable<Importacion> {
    const datos = new FormData();
    datos.append('archivo', archivo);
    datos.append('sede', sede);
    return this.http.post<Importacion>('/api/importaciones', datos);
  }

  /** Solo hay que mandar las columnas que cambian. */
  corregir(
    id: number,
    filaId: number,
    valores: Record<string, string>,
    excluida: boolean,
  ): Observable<Importacion> {
    return this.http.put<Importacion>(`/api/importaciones/${id}/filas/${filaId}`, {
      valores,
      excluida,
    });
  }

  confirmar(id: number): Observable<Importacion> {
    return this.http.post<Importacion>(`/api/importaciones/${id}/confirmar`, null);
  }

  cancelar(id: number): Observable<void> {
    return this.http.post<void>(`/api/importaciones/${id}/cancelar`, null);
  }

  descargarVacia(): Observable<Blob> {
    return this.descargar('/api/planillas/vacia', 'ISSUNNE planilla vacía.xlsx');
  }

  exportar(sede: Sede): Observable<Blob> {
    return this.descargar(`/api/planillas/exportar?sede=${sede}`, `ISSUNNE ${sede} ${hoy()}.xlsx`);
  }

  /** Un enlace común no serviría: el pedido tiene que llevar el token. */
  private descargar(url: string, nombre: string): Observable<Blob> {
    return this.http.get(url, { responseType: 'blob' }).pipe(
      tap((archivo) => {
        const enlace = document.createElement('a');
        enlace.href = URL.createObjectURL(archivo);
        enlace.download = nombre;
        enlace.click();
        // Algunos navegadores leen el archivo un rato después del clic.
        setTimeout(() => URL.revokeObjectURL(enlace.href), 60_000);
      }),
    );
  }
}
