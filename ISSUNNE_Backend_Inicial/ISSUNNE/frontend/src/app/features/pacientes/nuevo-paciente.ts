import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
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
import { CodigoPrograma, NOMBRES_PROGRAMA, RUTA_PROGRAMA } from './pacientes.models';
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
  /** Viene de la ruta: se registra en el programa del submódulo. */
  readonly programa = input.required<CodigoPrograma>();
  protected readonly ruta = computed(() => ['/pacientes', RUTA_PROGRAMA[this.programa()]]);
  /** Solo las sedes del usuario: la API no permite registrar en otras. */
  protected readonly sedes = this.auth.sedes();

  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  /** El DNI ya está registrado: pregunta de la API para agregar a esa persona a la sede. */
  protected readonly confirmar = signal<string | null>(null);

  protected readonly form = new FormGroup({
    personales: crearFormularioPersonal(),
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

  protected invalido(campo: 'sede' | 'fechaIngreso'): boolean {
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
        programas: [this.programa()],
        sede: f.sede as Sede,
        vincularExistente,
        fechaIngreso: f.fechaIngreso,
      })
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: (p) =>
          void this.router.navigate([...this.ruta(), p.pacienteId], {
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
