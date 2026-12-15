import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { Rol } from '../../core/auth/auth.models';
import { SelectorRoles } from './selector-roles';
import { mensajeDeErrorDeUsuario, UsuariosService } from './usuarios.service';

/** Las reglas de contraseña configuradas en la API (Program.cs). */
const REQUISITOS: { texto: string; cumple: (clave: string) => boolean }[] = [
  { texto: '10 caracteres o más', cumple: (c) => c.length >= 10 },
  { texto: 'una mayúscula', cumple: (c) => /[A-Z]/.test(c) },
  { texto: 'una minúscula', cumple: (c) => /[a-z]/.test(c) },
  { texto: 'un número', cumple: (c) => /[0-9]/.test(c) },
  { texto: 'un símbolo, por ejemplo - ! #', cumple: (c) => /[^A-Za-z0-9]/.test(c) },
];

@Component({
  selector: 'app-nuevo-usuario',
  imports: [ReactiveFormsModule, RouterLink, SelectorRoles],
  templateUrl: './nuevo-usuario.html',
})
export class NuevoUsuario {
  private readonly servicio = inject(UsuariosService);
  private readonly router = inject(Router);

  protected readonly requisitos = REQUISITOS;
  protected readonly roles = signal<Rol[]>([]);
  protected readonly verClave = signal(false);
  protected readonly intentado = signal(false);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    nombre: ['', [nombreValido, Validators.maxLength(160)]],
    // Identity usa el email como nombre de usuario y solo admite estos caracteres.
    email: [
      '',
      [
        Validators.required,
        Validators.email,
        Validators.maxLength(254),
        Validators.pattern(/^[A-Za-z0-9._@+-]+$/),
      ],
    ],
    password: ['', claveValida],
  });
  protected readonly clave = toSignal(this.form.controls.password.valueChanges, {
    initialValue: '',
  });

  protected invalido(campo: 'nombre' | 'email' | 'password'): boolean {
    const control = this.form.controls[campo];
    return control.invalid && control.touched;
  }

  protected guardar(): void {
    if (this.guardando()) return;
    this.intentado.set(true);
    if (this.form.invalid || this.roles().length === 0) {
      this.form.markAllAsTouched();
      this.error.set('Revisá los campos marcados.');
      return;
    }

    const { nombre, email, password } = this.form.getRawValue();
    this.guardando.set(true);
    this.error.set(null);
    this.servicio
      .crear({ nombre: nombre.trim(), email, password, roles: this.roles() })
      .pipe(finalize(() => this.guardando.set(false)))
      .subscribe({
        next: (u) =>
          void this.router.navigate(['/usuarios'], {
            state: { aviso: `Se creó el usuario ${u.nombre}. Pasale su contraseña en privado.` },
          }),
        error: (e: HttpErrorResponse) => this.error.set(mensajeDeErrorDeUsuario(e)),
      });
  }
}

function nombreValido(control: AbstractControl<string>): ValidationErrors | null {
  return control.value.trim().length >= 2 ? null : { nombre: true };
}

function claveValida(control: AbstractControl<string>): ValidationErrors | null {
  return REQUISITOS.every((r) => r.cumple(control.value)) ? null : { clave: true };
}
