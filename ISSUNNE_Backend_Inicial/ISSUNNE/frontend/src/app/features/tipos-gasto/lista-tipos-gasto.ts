import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { finalize, Observable } from 'rxjs';

import { NOMBRES_ROL, Sede } from '../../core/auth/auth.models';
import { mensajeDeError } from '../../shared/errores';
import { ClaseGasto } from '../pacientes/ficha.models';
import { CodigoPrograma, NOMBRES_PROGRAMA } from '../pacientes/pacientes.models';
import { CLASES_GASTO, TipoGastoSede } from './tipos-gasto.models';

/** La lista de una sede y un programa: agregar, cambiar el nombre, dejar de usar y volver a usar. */
@Component({
  selector: 'app-lista-tipos-gasto',
  templateUrl: './lista-tipos-gasto.html',
})
export class ListaTiposGasto {
  private readonly http = inject(HttpClient);

  readonly sede = input.required<Sede>();
  readonly programa = input.required<CodigoPrograma>();
  readonly tipos = input.required<TipoGastoSede[]>();
  /** Si el usuario tiene más de una sede, el título la nombra. */
  readonly conSede = input(false);
  readonly cambio = output<TipoGastoSede>();

  protected readonly clases = CLASES_GASTO;
  protected readonly prefijo = computed(() => `${this.sede()}-${this.programa()}`);
  protected readonly titulo = computed(
    () =>
      NOMBRES_PROGRAMA[this.programa()] + (this.conSede() ? ` en ${NOMBRES_ROL[this.sede()]}` : ''),
  );
  protected readonly porClase = computed(() =>
    CLASES_GASTO.map((c) => ({ ...c, tipos: this.tipos().filter((t) => t.clase === c.clase) })),
  );

  /** Código del que se está renombrando. */
  protected readonly renombrando = signal<string | null>(null);
  protected readonly nombreNuevo = signal('');
  protected readonly nuevo = signal('');
  protected readonly claseNueva = signal<ClaseGasto | null>(null);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly errores = signal<Record<string, string>>({});
  protected readonly aviso = signal<string | null>(null);

  protected texto(evento: Event): string {
    return (evento.target as HTMLInputElement).value;
  }

  protected renombrar(tipo: TipoGastoSede | null): void {
    this.limpiar();
    this.renombrando.set(tipo?.codigo ?? null);
    this.nombreNuevo.set(tipo?.nombre ?? '');
  }

  protected agregar(evento: Event): void {
    evento.preventDefault();
    this.renombrar(null);
    const nombre = this.nuevo().trim();
    const clase = this.claseNueva();
    const errores: Record<string, string> = {};
    if (!nombre) errores['nombre'] = 'Indicá el nombre.';
    if (!clase) errores['clase'] = 'Indicá si es un estudio o una atención.';
    if (Object.keys(errores).length > 0) {
      this.errores.set(errores);
      this.error.set('Hay datos para corregir.');
      return;
    }
    this.enviar(
      this.http.post<TipoGastoSede>('/api/tipos-gasto', {
        sede: this.sede(),
        programa: this.programa(),
        nombre,
        clase,
      }),
      (t) => {
        this.nuevo.set('');
        this.claseNueva.set(null);
        return `Se agregó ${t.nombre}.`;
      },
    );
  }

  protected guardarNombre(evento: Event, tipo: TipoGastoSede): void {
    evento.preventDefault();
    const nombre = this.nombreNuevo().trim();
    if (!nombre) {
      this.errores.set({ renombre: 'Indicá el nombre.' });
      return;
    }
    if (nombre === tipo.nombre) return this.renombrar(null);
    this.modificar(tipo, nombre, tipo.activo, (t) => `Ahora se llama ${t.nombre}.`);
  }

  protected alternar(tipo: TipoGastoSede): void {
    this.renombrar(null);
    this.modificar(tipo, tipo.nombre, !tipo.activo, (t) =>
      t.activo
        ? `${t.nombre} se vuelve a usar.`
        : `${t.nombre} ya no se puede elegir en gastos nuevos.`,
    );
  }

  private modificar(
    tipo: TipoGastoSede,
    nombre: string,
    activo: boolean,
    aviso: (t: TipoGastoSede) => string,
  ): void {
    const ruta = [tipo.sede, tipo.programa, tipo.codigo].map(encodeURIComponent).join('/');
    this.enviar(
      this.http.put<TipoGastoSede>(`/api/tipos-gasto/${ruta}`, { nombre, activo }),
      (t) => {
        this.renombrando.set(null);
        return aviso(t);
      },
    );
  }

  private enviar(pedido: Observable<TipoGastoSede>, aviso: (t: TipoGastoSede) => string): void {
    if (this.guardando()) return;
    this.guardando.set(true);
    this.error.set(null);
    this.errores.set({});
    this.aviso.set(null);
    pedido.pipe(finalize(() => this.guardando.set(false))).subscribe({
      next: (t) => {
        this.aviso.set(aviso(t));
        this.cambio.emit(t);
      },
      error: (e: HttpErrorResponse) => {
        const errores = e.error?.errores ?? {};
        // Al renombrar, el error del nombre va junto al que se renombra.
        if (this.renombrando() && errores['nombre'])
          this.errores.set({ renombre: errores['nombre'] });
        else this.errores.set(errores);
        this.error.set(mensajeDeError(e));
      },
    });
  }

  private limpiar(): void {
    this.error.set(null);
    this.errores.set({});
    this.aviso.set(null);
  }
}
