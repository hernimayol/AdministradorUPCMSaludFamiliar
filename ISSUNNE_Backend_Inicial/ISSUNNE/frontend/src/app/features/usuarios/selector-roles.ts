import { Component, input, model } from '@angular/core';

import { NOMBRES_ROL, Rol } from '../../core/auth/auth.models';

const OPCIONES: { rol: Rol; detalle: string }[] = [
  { rol: 'ADMINISTRADOR', detalle: 'Gestiona usuarios. No ve pacientes si no tiene otro rol.' },
  { rol: 'SALUD_FAMILIAR', detalle: 'Ve y registra pacientes de Salud Familiar.' },
  { rol: 'UPCM', detalle: 'Ve y registra pacientes de UPCM.' },
];

/** Casillas para elegir los roles de un usuario. */
@Component({
  selector: 'app-selector-roles',
  template: `
    <fieldset>
      <legend class="form-label fs-6">Roles *</legend>
      @for (opcion of opciones; track opcion.rol) {
        <div class="form-check mb-2">
          <input
            type="checkbox"
            class="form-check-input"
            [id]="prefijo() + '-' + opcion.rol"
            [checked]="roles().includes(opcion.rol)"
            [disabled]="opcion.rol === fijo()"
            [attr.aria-describedby]="prefijo() + '-' + opcion.rol + '-detalle'"
            (change)="alternar(opcion.rol)"
          />
          <label class="form-check-label" [attr.for]="prefijo() + '-' + opcion.rol">
            {{ nombres[opcion.rol] }}
          </label>
          <div class="form-text mt-0" [id]="prefijo() + '-' + opcion.rol + '-detalle'">
            {{ opcion.detalle }}
          </div>
        </div>
      }
    </fieldset>
  `,
})
export class SelectorRoles {
  /** Para que los id no se repitan en la página. */
  readonly prefijo = input.required<string>();
  readonly roles = model.required<Rol[]>();
  /** Rol que no se puede cambiar: un administrador no puede quitarse ese rol. */
  readonly fijo = input<Rol | null>(null);

  protected readonly opciones = OPCIONES;
  protected readonly nombres = NOMBRES_ROL;

  protected alternar(rol: Rol): void {
    this.roles.update((roles) =>
      roles.includes(rol) ? roles.filter((r) => r !== rol) : [...roles, rol],
    );
  }
}
