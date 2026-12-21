import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { NOMBRES_ROL, Sede } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import { hoy } from '../../shared/fechas';
import {
  CamposPersonales,
  crearFormularioPersonal,
  leerFormularioPersonal,
  noFutura,
} from './campos-personales';
import { NOMBRES_PROGRAMA, PROGRAMAS } from './pacientes.models';
import { PacientesService } from './pacientes.service';

@Component({
  selector: 'app-nuevo-paciente',
  imports: [CamposPersonales, ReactiveFormsModule, RouterLink],
  templateUrl: './nuevo-paciente.html',
})
export class NuevoPaciente {
  private readonly servicio = inject(PacientesService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  protected readonly hoy = hoy();
  protected readonly nombresPrograma = NOMBRES_PROGRAMA;
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly programas = PROGRAMAS;
  /** Solo las sedes del usuario: la API no permite registrar en otras. */
  protected readonly sedes = this.auth.sedes();

  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  /** El DNI ya está registrado: pregunta de la API para agregar a esa persona a la sede. */
  protected readonly confirmar = signal<string | null>(null);

  protected readonly form = new FormGroup({
    personales: crearFormularioPersonal(),
    programas: new FormGroup<Record<string, FormControl<boolean>>>(
      Object.fromEntries(
        this.programas.map((p) => [p, new FormControl(false, { nonNullable: true })]),
      ),
      { validators: algunoMarcado },
    ),
    // Con una sola sede, ya viene elegida y no se muestra.
    sede: new FormControl<Sede | ''>(this.sedes.length === 1 ? this.sedes[0] : '', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    fechaIngreso: new FormControl(this.hoy, {
      nonNullable: true,
      validators: [Validators.required, noFutura],
    }),
  });

  constructor() {
    // La pregunta vale para los datos con los que se hizo: si cambian, hay que volver a enviar.
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.confirmar.set(null));
  }

  protected invalido(campo: 'programas' | 'sede' | 'fechaIngreso'): boolean {
    const control: AbstractControl = this.form.controls[campo];
    return control.invalid && control.touched;
  }

  protected guardar(vincularExistente = false): void {
    if (this.guardando()) return;
    this.confirmar.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('Revisá los campos marcados.');
      return;
    }

    const f = this.form.getRawValue();
    this.guardando.set(true);
    this.error.set(null);
    this.servicio
      .crear({
        ...leerFormularioPersonal(this.form.controls.personales),
        programas: this.programas.filter((p) => f.programas[p]),
        sede: f.sede as Sede,
        vincularExistente,
        fechaIngreso: f.fechaIngreso,
      })
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: (p) =>
          void this.router.navigate(['/pacientes', p.pacienteId], {
            state: {
              aviso: vincularExistente
                ? 'Se agregó al paciente. Revisá que sus datos estén al día.'
                : 'El paciente se registró correctamente.',
            },
            replaceUrl: true,
          }),
        error: (e: HttpErrorResponse) =>
          (e.error?.codigo === 'DNI_YA_REGISTRADO' ? this.confirmar : this.error).set(
            mensajeDeError(e),
          ),
      });
  }
}

function algunoMarcado(control: AbstractControl): ValidationErrors | null {
  return Object.values(control.value).some(Boolean) ? null : { sinPrograma: true };
}
