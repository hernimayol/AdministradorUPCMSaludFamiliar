import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import { CodigoPrograma } from '../pacientes/pacientes.models';
import { ListaTiposGasto } from './lista-tipos-gasto';
import { TipoGastoSede } from './tipos-gasto.models';

const PROGRAMAS: CodigoPrograma[] = ['UPCM', 'SALUD_FAMILIAR'];

/** Los estudios y las atenciones que se eligen al cargar un gasto, de cada sede y programa del usuario. */
@Component({
  selector: 'app-tipos-gasto',
  imports: [ListaTiposGasto],
  template: `
    <h1 class="mt-4 mb-1">Estudios y atenciones</h1>
    <p class="text-muted mb-4">
      Son los que se eligen al cargar un gasto en la ficha. Cada sede tiene su lista para cada
      programa. Uno que ya no se usa se puede dejar de usar: los gastos cargados lo conservan.
    </p>
    @if (error(); as mensaje) {
      <div class="alert alert-danger" role="alert">{{ mensaje }}</div>
    } @else if (grupos(); as lista) {
      @for (g of lista; track g.sede) {
        @if (lista.length > 1) {
          <h2 class="h4 border-bottom pb-2 mb-3">Sede {{ nombresSede[g.sede] }}</h2>
        }
        <div class="row">
          @for (p of g.programas; track p.programa) {
            <div class="col-lg-6">
              <app-lista-tipos-gasto
                [sede]="g.sede"
                [programa]="p.programa"
                [tipos]="p.tipos"
                [conSede]="lista.length > 1"
                (cambio)="reemplazar($event)"
              />
            </div>
          }
        </div>
      }
    } @else {
      <p class="text-muted" role="status">Cargando…</p>
    }
  `,
})
export class TiposGasto implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly sedes = inject(AuthService).sedes();

  protected readonly nombresSede = NOMBRES_ROL;
  private readonly tipos = signal<TipoGastoSede[] | null>(null);
  protected readonly error = signal<string | null>(null);

  /** Por sede y programa, en el orden de siempre. */
  protected readonly grupos = computed(() => {
    const tipos = this.tipos();
    if (!tipos) return null;
    return this.sedes.map((sede) => ({
      sede,
      programas: PROGRAMAS.map((programa) => ({
        programa,
        tipos: tipos.filter((t) => t.sede === sede && t.programa === programa),
      })),
    }));
  });

  ngOnInit(): void {
    this.http.get<TipoGastoSede[]>('/api/tipos-gasto').subscribe({
      next: (tipos) => this.tipos.set(tipos),
      error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
    });
  }

  /** El que se agregó va al final de su lista; el que se modificó queda en su lugar. */
  protected reemplazar(tipo: TipoGastoSede): void {
    const igual = (t: TipoGastoSede) =>
      t.sede === tipo.sede && t.programa === tipo.programa && t.codigo === tipo.codigo;
    this.tipos.update((lista) =>
      lista!.some(igual) ? lista!.map((t) => (igual(t) ? tipo : t)) : [...lista!, tipo],
    );
  }
}
