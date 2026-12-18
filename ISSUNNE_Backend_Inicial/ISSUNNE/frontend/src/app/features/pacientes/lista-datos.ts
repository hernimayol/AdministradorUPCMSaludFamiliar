import { Component, computed, input } from '@angular/core';

import { agrupar, ColumnaFicha, mostrarDato, Valores } from './ficha.models';

/** Los datos que se conocen, con su título. Los que faltan no se muestran. */
@Component({
  selector: 'app-lista-datos',
  templateUrl: './lista-datos.html',
})
export class ListaDatos {
  readonly columnas = input.required<ColumnaFicha[]>();
  readonly valores = input.required<Valores>();

  protected readonly mostrarDato = mostrarDato;
  protected readonly grupos = computed(() =>
    agrupar(this.columnas().filter((c) => this.valores()[c.clave] !== undefined)),
  );
}
