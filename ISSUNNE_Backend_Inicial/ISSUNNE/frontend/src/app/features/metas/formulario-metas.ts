import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { finalize } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { mensajeDeError } from '../../shared/errores';
import { leerLimite, MetasDeSede } from './metas.models';

/** Las metas de una sede. */
@Component({
  selector: 'app-formulario-metas',
  templateUrl: './formulario-metas.html',
})
export class FormularioMetas {
  private readonly http = inject(HttpClient);

  readonly datos = input.required<MetasDeSede>();
  readonly cambio = output<MetasDeSede>();

  protected readonly nombre = computed(() => NOMBRES_ROL[this.datos().sede]);
  /** Lo escrito, por código. Lo que no se tocó no está. */
  private readonly escritos = signal<Record<string, string>>({});
  protected readonly errores = signal<Record<string, string>>({});
  protected readonly error = signal<string | null>(null);
  protected readonly aviso = signal<string | null>(null);
  protected readonly guardando = signal(false);

  protected mostrar(codigo: string, valor: number): string {
    return this.escritos()[codigo] ?? String(valor).replace('.', ',');
  }

  protected escribir(codigo: string, evento: Event): void {
    const texto = (evento.target as HTMLInputElement).value;
    this.escritos.update((e) => ({ ...e, [codigo]: texto }));
  }

  protected guardar(evento: Event): void {
    evento.preventDefault();
    if (this.guardando()) return;
    this.aviso.set(null);
    this.error.set(null);

    const valores: Record<string, number> = {};
    const errores: Record<string, string> = {};
    for (const limite of this.datos().metas.flatMap((m) => m.limites)) {
      const escrito = this.escritos()[limite.codigo];
      if (escrito === undefined) continue;
      const leido = leerLimite(escrito, limite);
      if (typeof leido === 'string') errores[limite.codigo] = leido;
      else if (leido !== limite.valor) valores[limite.codigo] = leido;
    }
    this.errores.set(errores);
    if (Object.keys(errores).length > 0) return this.error.set('Revisá los datos marcados.');
    if (Object.keys(valores).length === 0) return this.error.set('No cambiaste ninguna meta.');

    this.guardando.set(true);
    this.http
      .put<MetasDeSede>(`/api/metas/${this.datos().sede}`, { valores })
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: (guardadas) => {
          this.escritos.set({});
          this.cambio.emit(guardadas);
          this.aviso.set(`Se guardaron las metas de ${this.nombre()}.`);
        },
        error: (e: HttpErrorResponse) => {
          this.errores.set(e.error?.errores ?? {});
          this.error.set(mensajeDeError(e));
        },
      });
  }
}
