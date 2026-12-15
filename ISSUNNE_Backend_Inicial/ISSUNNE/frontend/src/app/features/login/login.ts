import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Página a la que volver después de entrar (?volver=...). */
  readonly volver = input<string>();
  /** Presente si la sesión anterior venció (?vencida=1). */
  readonly vencida = input<string>();

  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected mostrarError(campo: 'email' | 'password'): boolean {
    const control = this.form.controls[campo];
    return control.invalid && control.touched;
  }

  protected enviar(): void {
    if (this.enviando()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { email, password } = this.form.getRawValue();
    this.enviando.set(true);
    this.error.set(null);
    this.auth
      .iniciarSesion(email.trim(), password)
      .pipe(finalize(() => this.enviando.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl(rutaInterna(this.volver())),
        error: (e: HttpErrorResponse) => {
          this.form.controls.password.reset();
          this.error.set(mensajeDeError(e));
        },
      });
  }
}

/** Solo acepta rutas de esta aplicación, para que un enlace armado no lleve a otro sitio. */
function rutaInterna(ruta: string | undefined): string {
  return ruta?.startsWith('/') && !ruta.startsWith('//') ? ruta : '/';
}

function mensajeDeError(e: HttpErrorResponse): string {
  if (e.status === 401 && e.error?.mensaje) return e.error.mensaje;
  if (e.status === 400) return 'Revisá el email y la contraseña.';
  return 'No se pudo conectar con el servidor. Probá de nuevo en unos minutos.';
}
