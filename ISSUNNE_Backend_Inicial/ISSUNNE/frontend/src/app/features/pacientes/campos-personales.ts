import { Component, input } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';

import { hoy } from '../../shared/fechas';
import { DatosPersonales } from './pacientes.models';

export type FormularioPersonal = ReturnType<typeof crearFormularioPersonal>;

/** Los datos de la persona. Los usan el alta y la modificación. */
@Component({
  selector: 'app-campos-personales',
  imports: [ReactiveFormsModule],
  templateUrl: './campos-personales.html',
})
export class CamposPersonales {
  readonly form = input.required<FormularioPersonal>();

  protected readonly hoy = hoy();

  protected invalido(campo: 'nombre' | 'dni' | 'fechaNacimiento' | 'email'): boolean {
    const control = this.form().controls[campo];
    const conError = control.invalid || (campo === 'dni' && this.form().hasError('dniIncompleto'));
    return conError && control.touched;
  }
}

/** Las mismas reglas que valida la API (DatosPersonalesRequest y PacientesController). */
export function crearFormularioPersonal(datos?: DatosPersonales) {
  const texto = (valor: string | null | undefined, ...validators: ValidatorFn[]) =>
    new FormControl(valor ?? '', { nonNullable: true, validators });
  return new FormGroup(
    {
      nombre: texto(datos?.nombre, nombreValido, Validators.maxLength(120)),
      apellido: texto(datos?.apellido, Validators.maxLength(120)),
      dni: texto(datos?.dni, Validators.maxLength(20)),
      dniValidado: new FormControl(datos?.dniValidado ?? false, { nonNullable: true }),
      fechaNacimiento: texto(datos?.fechaNacimiento?.slice(0, 10), noFutura),
      sexo: texto(datos?.sexo),
      telefono: texto(datos?.telefono, Validators.maxLength(40)),
      email: texto(datos?.email, Validators.email, Validators.maxLength(254)),
      observacionesIdentidad: texto(datos?.observacionesIdentidad, Validators.maxLength(1000)),
    },
    { validators: dniValidadoCompleto },
  );
}

/** Lo escrito, como lo espera la API: lo que está vacío va como null. */
export function leerFormularioPersonal(form: FormularioPersonal): DatosPersonales {
  const f = form.getRawValue();
  return {
    nombre: f.nombre.trim(),
    apellido: oNulo(f.apellido),
    dni: oNulo(f.dni),
    dniValidado: f.dniValidado,
    fechaNacimiento: oNulo(f.fechaNacimiento),
    sexo: oNulo(f.sexo),
    telefono: oNulo(f.telefono),
    email: oNulo(f.email),
    observacionesIdentidad: oNulo(f.observacionesIdentidad),
  };
}

function oNulo(valor: string): string | null {
  return valor.trim() || null;
}

function nombreValido(control: AbstractControl<string>): ValidationErrors | null {
  return control.value.trim().length >= 2 ? null : { nombre: true };
}

/** Las fechas aaaa-mm-dd se pueden comparar como texto. */
export function noFutura(control: AbstractControl<string>): ValidationErrors | null {
  return control.value > hoy() ? { futura: true } : null;
}

function dniValidadoCompleto(control: AbstractControl): ValidationErrors | null {
  const { dni, dniValidado } = control.value as { dni: string; dniValidado: boolean };
  return dniValidado && !/^\d{7,8}$/.test(dni.replace(/\D/g, '')) ? { dniIncompleto: true } : null;
}
