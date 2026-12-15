import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import { hoy } from '../../shared/fechas';
import { PROGRAMAS } from './pacientes.models';
import { PacientesService } from './pacientes.service';

@Component({
  selector: 'app-nuevo-paciente',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './nuevo-paciente.html',
})
export class NuevoPaciente {
  private readonly servicio = inject(PacientesService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  protected readonly hoy = hoy();
  protected readonly nombres = NOMBRES_ROL;
  /** Solo los programas del usuario: la API no permite registrar en otros. */
  protected readonly programas = PROGRAMAS.filter((p) => this.auth.tieneAlgunRol([p]));

  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);

  // Las mismas reglas que valida la API (CrearPacienteRequest y PacientesController),
  // y además que las fechas no sean futuras.
  protected readonly form = new FormGroup(
    {
      nombre: campoTexto(nombreValido, Validators.maxLength(120)),
      apellido: campoTexto(Validators.maxLength(120)),
      dni: campoTexto(Validators.maxLength(20)),
      dniValidado: new FormControl(false, { nonNullable: true }),
      fechaNacimiento: campoTexto(noFutura),
      sexo: campoTexto(),
      telefono: campoTexto(Validators.maxLength(40)),
      email: campoTexto(Validators.email, Validators.maxLength(254)),
      observacionesIdentidad: campoTexto(Validators.maxLength(1000)),
      // Con un solo programa posible, ya viene marcado.
      programas: new FormGroup<Record<string, FormControl<boolean>>>(
        Object.fromEntries(
          this.programas.map((p) => [
            p,
            new FormControl(this.programas.length === 1, { nonNullable: true }),
          ]),
        ),
        { validators: algunoMarcado },
      ),
      fechaIngreso: new FormControl(this.hoy, {
        nonNullable: true,
        validators: [Validators.required, noFutura],
      }),
    },
    { validators: dniValidadoCompleto },
  );

  protected invalido(
    campo: 'nombre' | 'dni' | 'fechaNacimiento' | 'email' | 'programas' | 'fechaIngreso',
  ): boolean {
    const control: AbstractControl = this.form.controls[campo];
    const conError = control.invalid || (campo === 'dni' && this.form.hasError('dniIncompleto'));
    return conError && control.touched;
  }

  protected guardar(): void {
    if (this.guardando()) return;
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
        nombre: f.nombre.trim(),
        apellido: oNulo(f.apellido),
        dni: oNulo(f.dni),
        dniValidado: f.dniValidado,
        fechaNacimiento: oNulo(f.fechaNacimiento),
        sexo: oNulo(f.sexo),
        telefono: oNulo(f.telefono),
        email: oNulo(f.email),
        observacionesIdentidad: oNulo(f.observacionesIdentidad),
        programas: this.programas.filter((p) => f.programas[p]),
        fechaIngreso: f.fechaIngreso,
      })
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: (p) =>
          void this.router.navigate(['/pacientes', p.pacienteId], {
            state: { creado: true },
            replaceUrl: true,
          }),
        error: (e: HttpErrorResponse) =>
          this.error.set(
            e.status === 409
              ? 'Ya existe un paciente con ese DNI validado. Si no aparece al buscarlo, puede estar registrado en otro programa.'
              : mensajeDeError(e),
          ),
      });
  }
}

function campoTexto(...validators: ValidatorFn[]): FormControl<string> {
  return new FormControl('', { nonNullable: true, validators });
}

function oNulo(valor: string): string | null {
  return valor.trim() || null;
}

function nombreValido(control: AbstractControl<string>): ValidationErrors | null {
  return control.value.trim().length >= 2 ? null : { nombre: true };
}

/** Las fechas aaaa-mm-dd se pueden comparar como texto. */
function noFutura(control: AbstractControl<string>): ValidationErrors | null {
  return control.value > hoy() ? { futura: true } : null;
}

function algunoMarcado(control: AbstractControl): ValidationErrors | null {
  return Object.values(control.value).some(Boolean) ? null : { sinPrograma: true };
}

function dniValidadoCompleto(control: AbstractControl): ValidationErrors | null {
  const { dni, dniValidado } = control.value as { dni: string; dniValidado: boolean };
  return dniValidado && !/^\d{7,8}$/.test(dni.replace(/\D/g, '')) ? { dniIncompleto: true } : null;
}
