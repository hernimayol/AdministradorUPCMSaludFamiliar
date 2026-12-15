import { Component, input } from '@angular/core';

/** Pantalla provisoria para los módulos que todavía no se hicieron. */
@Component({
  selector: 'app-en-construccion',
  template: `
    <h1 class="mt-4">{{ titulo() }}</h1>
    <p class="text-muted">Esta pantalla todavía está en construcción.</p>
  `,
})
export class EnConstruccion {
  /** Viene de "data" en la ruta. */
  readonly titulo = input.required<string>();
}
