import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { finalize } from 'rxjs';

import { mensajeDeError } from '../../shared/errores';
import { ProgramaFicha } from './ficha.models';
import { FichaService } from './ficha.service';

interface Fila {
  nombreCompleto: string;
  dni: string;
}

/** Salud Familiar: si el paciente tiene familiares que también son afiliados de ISSUNNE, y quiénes son. */
@Component({
  selector: 'app-familiares',
  templateUrl: './familiares.html',
})
export class Familiares {
  private readonly servicio = inject(FichaService);

  readonly pacienteId = input.required<number>();
  readonly programa = input.required<ProgramaFicha>();
  readonly cambio = output<ProgramaFicha>();

  protected readonly datos = computed(() => this.programa().familiares!);
  protected readonly prefijo = computed(() => `v${this.programa().vinculoId}-familiares`);

  protected readonly editando = signal(false);
  protected readonly posee = signal<boolean | null>(null);
  protected readonly filas = signal<Fila[]>([]);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly errores = signal<Record<string, string>>({});
  protected readonly aviso = signal<string | null>(null);

  protected mostrarDni(dni: string): string {
    return dni.replace(/\B(?=(\d{3})+$)/g, '.');
  }

  protected abrir(): void {
    const { posee, lista } = this.datos();
    this.posee.set(posee);
    this.filas.set(lista.map(({ nombreCompleto, dni }) => ({ nombreCompleto, dni })));
    this.limpiar();
    this.editando.set(true);
  }

  protected cerrar(): void {
    this.limpiar();
    this.editando.set(false);
  }

  protected responder(posee: boolean): void {
    this.posee.set(posee);
    // Con "sí" hace falta al menos uno: se abre el primero para completarlo.
    if (posee && this.filas().length === 0) this.agregar();
  }

  protected agregar(): void {
    this.filas.update((f) => [...f, { nombreCompleto: '', dni: '' }]);
  }

  protected quitar(i: number): void {
    this.filas.update((f) => f.filter((_, j) => j !== i));
    this.errores.set({});
  }

  protected escribir(i: number, dato: keyof Fila, evento: Event): void {
    const valor = (evento.target as HTMLInputElement).value;
    this.filas.update((f) => f.map((fila, j) => (j === i ? { ...fila, [dato]: valor } : fila)));
  }

  protected guardar(evento: Event): void {
    evento.preventDefault();
    if (this.guardando()) return;
    const posee = this.posee();
    // Con "no", la lista se vacía.
    const lista = posee
      ? this.filas().map((f) => ({ nombreCompleto: f.nombreCompleto.trim(), dni: f.dni.trim() }))
      : [];
    const errores: Record<string, string> = {};
    if (posee === null) errores['posee'] = 'Respondé si tiene familiares afiliados.';
    lista.forEach((f, i) => {
      if (!f.nombreCompleto) errores[`lista[${i}].nombreCompleto`] = 'Indicá el nombre completo.';
      if (!f.dni) errores[`lista[${i}].dni`] = 'Indicá el DNI.';
    });
    if (posee && lista.length === 0)
      errores['posee'] = 'Agregá al menos un familiar, o respondé que no.';
    if (Object.keys(errores).length > 0) {
      this.errores.set(errores);
      this.error.set('Revisá los datos marcados.');
      return;
    }
    this.guardando.set(true);
    this.error.set(null);
    this.errores.set({});
    this.servicio
      .guardarFamiliares(this.pacienteId(), this.programa().vinculoId, { posee, lista })
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: (programa) => {
          this.editando.set(false);
          this.aviso.set('Se guardaron los familiares afiliados.');
          this.cambio.emit(programa);
        },
        error: (e: HttpErrorResponse) => {
          this.errores.set(e.error?.errores ?? {});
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
