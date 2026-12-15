import { Component, input, signal } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  ReactiveFormsModule,
  ValidationErrors,
} from '@angular/forms';

/** Las reglas de contraseña configuradas en la API (Program.cs). */
const REQUISITOS: { texto: string; cumple: (clave: string) => boolean }[] = [
  { texto: '10 caracteres o más', cumple: (c) => c.length >= 10 },
  { texto: 'una mayúscula', cumple: (c) => /[A-Z]/.test(c) },
  { texto: 'una minúscula', cumple: (c) => /[a-z]/.test(c) },
  { texto: 'un número', cumple: (c) => /[0-9]/.test(c) },
  { texto: 'un símbolo, por ejemplo - ! #', cumple: (c) => /[^A-Za-z0-9]/.test(c) },
];

export function claveValida(control: AbstractControl<string>): ValidationErrors | null {
  return REQUISITOS.every((r) => r.cumple(control.value)) ? null : { clave: true };
}

/** Campo para elegir una contraseña, con los requisitos que se marcan al cumplirse. */
@Component({
  selector: 'app-clave-nueva',
  imports: [ReactiveFormsModule],
  template: `
    <label class="form-label" [attr.for]="idCampo()">{{ etiqueta() }} *</label>
    <div class="input-group">
      <input
        class="form-control"
        autocomplete="new-password"
        [id]="idCampo()"
        [formControl]="control()"
        [type]="visible() ? 'text' : 'password'"
        [class.is-invalid]="control().invalid && control().touched"
        [attr.aria-invalid]="control().invalid && control().touched"
        aria-required="true"
        [attr.aria-describedby]="idCampo() + '-requisitos'"
      />
      <button
        type="button"
        class="btn btn-outline-secondary"
        [attr.aria-pressed]="visible()"
        aria-label="Mostrar la contraseña"
        (click)="visible.set(!visible())"
      >
        {{ visible() ? 'Ocultar' : 'Mostrar' }}
      </button>
    </div>
    <div class="form-text" [id]="idCampo() + '-requisitos'">
      Tiene que tener:
      <ul class="list-unstyled mb-0">
        @for (r of requisitos; track r.texto) {
          @let cumplido = r.cumple(control().value);
          <li [class.text-success]="cumplido">
            <span aria-hidden="true">{{ cumplido ? '✓' : '○' }}</span>
            {{ r.texto }}
            @if (cumplido) {
              <span class="visually-hidden">(cumplido)</span>
            }
          </li>
        }
      </ul>
    </div>
  `,
})
export class ClaveNueva {
  /** Tiene que usar el validador `claveValida`. */
  readonly control = input.required<FormControl<string>>();
  readonly idCampo = input.required<string>();
  readonly etiqueta = input.required<string>();

  protected readonly requisitos = REQUISITOS;
  protected readonly visible = signal(false);
}
