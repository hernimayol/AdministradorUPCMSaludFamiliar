import { Component, computed, input } from '@angular/core';

/** Colores con texto blanco legible; cada nombre usa siempre el mismo. */
const COLORES = [
  '#0d6efd',
  '#6f42c1',
  '#d63384',
  '#198754',
  '#0f766e',
  '#b45309',
  '#475569',
  '#c2410c',
];

/** Un círculo con las iniciales del nombre, en lugar de una foto. */
@Component({
  selector: 'app-avatar',
  template: `{{ iniciales() }}`,
  host: {
    'aria-hidden': 'true',
    class:
      'd-inline-flex align-items-center justify-content-center rounded-circle text-white fw-semibold',
    '[style.width.rem]': 'tamano()',
    '[style.height.rem]': 'tamano()',
    '[style.flex]': '"0 0 " + tamano() + "rem"',
    '[style.font-size.rem]': 'tamano() * 0.4',
    '[style.background-color]': 'color()',
  },
})
export class Avatar {
  readonly nombre = input.required<string>();
  /** En rem. */
  readonly tamano = input(2.5);

  protected readonly iniciales = computed(() => iniciales(this.nombre()));
  protected readonly color = computed(() => {
    let suma = 0;
    for (const letra of this.nombre()) suma = (suma * 31 + letra.charCodeAt(0)) >>> 0;
    return COLORES[suma % COLORES.length];
  });
}

/** "Ana María Pérez" → "AP"; "Corrientes" → "CO". */
export function iniciales(nombre: string): string {
  const palabras = nombre.trim().split(/\s+/).filter(Boolean);
  if (palabras.length === 0) return '?';
  if (palabras.length === 1) return palabras[0].slice(0, 2).toUpperCase();
  return (palabras[0][0] + palabras.at(-1)![0]).toUpperCase();
}
