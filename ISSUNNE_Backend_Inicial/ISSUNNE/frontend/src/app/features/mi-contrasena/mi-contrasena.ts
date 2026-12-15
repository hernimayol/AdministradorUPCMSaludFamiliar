import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { ClaveNueva, claveValida } from '../../shared/clave-nueva';
import { mensajeDeError } from '../../shared/errores';

/** Cada usuario cambia su propia contraseña, sin importar el rol. */
@Component({
  selector: 'app-mi-contrasena',
  imports: [ClaveNueva, ReactiveFormsModule, RouterLink],
  templateUrl: './mi-contrasena.html',
})
export class MiContrasena {
  protected readonly auth = inject(AuthService);

  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly aviso = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      actual: ['', Validators.required],
      nueva: ['', claveValida],
      repetida: ['', Validators.required],
    },
    { validators: clavesCoherentes },
  );

  protected invalido(campo: 'actual' | 'repetida'): boolean {
    const control = this.form.controls[campo];
    return control.touched && (control.invalid || (campo === 'repetida' && this.noCoincide()));
  }

  protected noCoincide(): boolean {
    return this.form.hasError('noCoincide');
  }

  protected guardar(): void {
    if (this.guardando()) return;
    this.aviso.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set(
        this.form.hasError('repiteActual')
          ? 'La contraseña nueva tiene que ser distinta de la actual.'
          : 'Revisá los campos marcados.',
      );
      return;
    }

    const { actual, nueva } = this.form.getRawValue();
    this.guardando.set(true);
    this.error.set(null);
    this.auth
      .cambiarClave(actual, nueva)
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: () => {
          this.form.reset();
          this.aviso.set(
            'Se cambió tu contraseña. Si tenías la sesión abierta en otro lugar, se cerró.',
          );
        },
        error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
      });
  }
}

function clavesCoherentes(form: AbstractControl): ValidationErrors | null {
  const { actual, nueva, repetida } = form.value;
  if (nueva !== repetida) return { noCoincide: true };
  return nueva && nueva === actual ? { repiteActual: true } : null;
}
