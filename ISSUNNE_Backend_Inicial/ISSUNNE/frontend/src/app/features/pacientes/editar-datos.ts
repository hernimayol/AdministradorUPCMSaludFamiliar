import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { finalize } from 'rxjs';

import { mensajeDeError } from '../../shared/errores';
import {
  CamposPersonales,
  crearFormularioPersonal,
  FormularioPersonal,
  leerFormularioPersonal,
} from './campos-personales';
import { Ficha } from './ficha.models';
import { PacientesService } from './pacientes.service';

/** Corrige los datos personales de un paciente ya registrado. */
@Component({
  selector: 'app-editar-datos',
  imports: [CamposPersonales, ReactiveFormsModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="guardar()" novalidate>
      <app-campos-personales [form]="form" />
      <p class="small text-muted mt-3">
        Si la persona también se atiende en la otra sede, el cambio se ve en las dos.
      </p>
      @if (error(); as mensaje) {
        <div class="alert alert-danger" role="alert">{{ mensaje }}</div>
      }
      <div class="d-flex flex-wrap gap-2">
        <button type="submit" class="btn btn-primary" [disabled]="guardando()">
          {{ guardando() ? 'Guardando…' : 'Guardar' }}
        </button>
        <button
          type="button"
          class="btn btn-outline-secondary"
          [disabled]="guardando()"
          (click)="cancelar.emit()"
        >
          Cancelar
        </button>
      </div>
    </form>
  `,
})
export class EditarDatos implements OnInit {
  private readonly servicio = inject(PacientesService);

  readonly paciente = input.required<Ficha>();
  readonly guardado = output<void>();
  readonly cancelar = output<void>();

  protected form!: FormularioPersonal;
  /** Para saber si se cambió algo. */
  private original = '';
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.form = crearFormularioPersonal(this.paciente());
    this.original = JSON.stringify(leerFormularioPersonal(this.form));
  }

  protected guardar(): void {
    if (this.guardando()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('Revisá los campos marcados.');
      return;
    }
    const datos = leerFormularioPersonal(this.form);
    if (JSON.stringify(datos) === this.original) {
      this.error.set('No cambiaste ningún dato.');
      return;
    }

    this.guardando.set(true);
    this.error.set(null);
    this.servicio
      .modificar(this.paciente().pacienteId, datos)
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: () => this.guardado.emit(),
        error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
      });
  }
}
