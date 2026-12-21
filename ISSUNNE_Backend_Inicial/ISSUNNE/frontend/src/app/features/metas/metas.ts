import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';

import { mensajeDeError } from '../../shared/errores';
import { FormularioMetas } from './formulario-metas';
import { MetasDeSede } from './metas.models';

/** Las metas de UPCM de cada sede del usuario. */
@Component({
  selector: 'app-metas',
  imports: [FormularioMetas],
  template: `
    <h1 class="mt-4 mb-1">Metas de UPCM</h1>
    <p class="text-muted mb-4">
      Se comparan con la última medición de cada paciente. Al cambiar una meta, se actualizan todas
      las fichas y los gráficos de la sede.
    </p>
    @if (error(); as mensaje) {
      <div class="alert alert-danger" role="alert">{{ mensaje }}</div>
    } @else if (sedes(); as lista) {
      <div class="row">
        @for (s of lista; track s.sede) {
          <div class="col-lg-6">
            <app-formulario-metas [datos]="s" (cambio)="reemplazar($event)" />
          </div>
        }
      </div>
    } @else {
      <p class="text-muted" role="status">Cargando…</p>
    }
  `,
})
export class Metas implements OnInit {
  private readonly http = inject(HttpClient);

  protected readonly sedes = signal<MetasDeSede[] | null>(null);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.http.get<MetasDeSede[]>('/api/metas').subscribe({
      next: (sedes) => this.sedes.set(sedes),
      error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
    });
  }

  protected reemplazar(nueva: MetasDeSede): void {
    this.sedes.update((lista) => lista!.map((s) => (s.sede === nueva.sede ? nueva : s)));
  }
}
