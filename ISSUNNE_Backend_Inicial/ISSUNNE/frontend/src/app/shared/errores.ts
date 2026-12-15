import { HttpErrorResponse } from '@angular/common/http';

/** Convierte un error de la API en un texto para mostrar. */
export function mensajeDeError(e: HttpErrorResponse): string {
  if (e.status === 0 || e.status >= 500)
    return 'No se pudo conectar con el servidor. Probá de nuevo en unos minutos.';
  // Errores propios de la API: { mensaje }.
  if (typeof e.error?.mensaje === 'string') return e.error.mensaje;
  // Validaciones de ASP.NET: { errors: { Campo: ["..."] } }.
  if (e.error?.errors) return Object.values<string[]>(e.error.errors).flat().join(' ');
  if (e.status === 403) return 'No tenés permiso para hacer esto.';
  if (e.status === 404) return 'No se encontró lo que buscás.';
  return 'No se pudo completar la operación.';
}
