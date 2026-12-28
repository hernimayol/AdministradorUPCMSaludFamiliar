import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { catchError, from, map, Observable, switchMap, throwError } from 'rxjs';

/**
 * Descarga un archivo de la API y lo guarda con ese nombre. Un enlace común no serviría: el pedido tiene que llevar el
 * token. Si la API responde con un error, lo devuelve con el JSON leído, para que se vea su mensaje.
 */
export function descargarArchivo(
  http: HttpClient,
  url: string,
  nombre: string,
  params?: HttpParams | Record<string, string>,
): Observable<void> {
  return http.get(url, { params, responseType: 'blob' }).pipe(
    catchError((e: HttpErrorResponse) =>
      e.error instanceof Blob
        ? from(e.error.text()).pipe(switchMap((texto) => throwError(() => conJson(e, texto))))
        : throwError(() => e),
    ),
    map((archivo) => guardar(archivo, nombre)),
  );
}

function conJson(e: HttpErrorResponse, texto: string): HttpErrorResponse {
  let error: unknown = texto;
  try {
    error = JSON.parse(texto);
  } catch {
    // No era JSON: queda el texto.
  }
  return new HttpErrorResponse({
    error,
    headers: e.headers,
    status: e.status,
    statusText: e.statusText,
    url: e.url ?? undefined,
  });
}

function guardar(archivo: Blob, nombre: string): void {
  const enlace = document.createElement('a');
  enlace.href = URL.createObjectURL(archivo);
  enlace.download = nombre;
  enlace.click();
  // Algunos navegadores leen el archivo un rato después del clic.
  setTimeout(() => URL.revokeObjectURL(enlace.href), 60_000);
}
