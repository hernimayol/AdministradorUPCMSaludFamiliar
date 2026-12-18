import { Component, computed, input, OnInit, output, signal } from '@angular/core';
import { FormControl, FormRecord, ReactiveFormsModule } from '@angular/forms';

import { hoy } from '../../shared/fechas';
import { agrupar, ColumnaFicha, Valores } from './ficha.models';

/** Textos que suelen ser largos: llevan varios renglones. */
const LARGOS = new Set([
  'diagnosticos',
  'otrosFactores',
  'derivaciones',
  'estudiosPedidos',
  'motivoAusencia',
  'conducta',
  'antecedentes',
  'observaciones',
]);

/**
 * Formulario armado a partir de una lista de columnas. Informa solo los datos que cambiaron: guardar los demás
 * podría pisar lo que otra persona cargó mientras tanto. Los valores los valida la API.
 */
@Component({
  selector: 'app-formulario-datos',
  imports: [ReactiveFormsModule],
  templateUrl: './formulario-datos.html',
})
export class FormularioDatos implements OnInit {
  readonly columnas = input.required<ColumnaFicha[]>();
  readonly valores = input<Valores>({});
  /** Para que los id de los campos no se repitan entre formularios. */
  readonly prefijo = input.required<string>();
  readonly obligatorias = input<string[]>([]);
  readonly guardando = input(false);
  readonly error = input<string | null>(null);
  /** Errores de la API, por dato. */
  readonly errores = input<Record<string, string>>({});

  readonly guardar = output<Record<string, string>>();
  readonly cancelar = output<void>();

  protected readonly hoy = hoy();
  protected readonly detalleDe = detalleDe;
  protected readonly grupos = computed(() => agrupar(this.columnas()));
  protected readonly sinCambios = signal(false);
  protected readonly form = new FormRecord<FormControl<string>>({});
  private readonly inicial: Record<string, string> = {};

  ngOnInit(): void {
    for (const columna of this.columnas()) {
      const texto = this.texto(columna);
      this.inicial[columna.clave] = texto;
      if (columna.tipo === 'FACTOR') {
        const factor = /^(Sí|No)(?:: ([\s\S]*))?$/.exec(texto);
        this.agregar(columna.clave, factor?.[1] ?? '');
        this.agregar(detalleDe(columna.clave), factor ? (factor[2] ?? '') : texto);
      } else {
        this.agregar(columna.clave, texto);
      }
    }
  }

  protected control(columna: ColumnaFicha): 'fecha' | 'lista' | 'factor' | 'largo' | 'texto' {
    if (columna.tipo === 'FECHA') return 'fecha';
    if (columna.tipo === 'FACTOR') return 'factor';
    if (columna.opciones.length > 0) return 'lista';
    return LARGOS.has(columna.clave) ? 'largo' : 'texto';
  }

  /** Lo importado puede tener una respuesta que no está entre las sugeridas: no se pierde al abrir el formulario. */
  protected opciones(columna: ColumnaFicha): string[] {
    const actual = this.inicial[columna.clave];
    return actual && !columna.opciones.includes(actual)
      ? [...columna.opciones, actual]
      : columna.opciones;
  }

  protected enviar(): void {
    if (this.guardando()) return;
    const datos = this.form.getRawValue();
    const cambios: Record<string, string> = {};
    for (const columna of this.columnas()) {
      let valor = datos[columna.clave].trim();
      if (columna.tipo === 'FACTOR') {
        const detalle = datos[detalleDe(columna.clave)].trim();
        valor = [valor, detalle].filter(Boolean).join(': ');
      }
      if (valor !== this.inicial[columna.clave].trim()) cambios[columna.clave] = valor;
    }
    this.sinCambios.set(Object.keys(cambios).length === 0);
    if (!this.sinCambios()) this.guardar.emit(cambios);
  }

  private agregar(clave: string, valor: string): void {
    this.form.addControl(clave, new FormControl(valor, { nonNullable: true }));
  }

  private texto(columna: ColumnaFicha): string {
    const valor = this.valores()[columna.clave];
    return typeof valor === 'number' ? String(valor).replace('.', ',') : (valor ?? '');
  }
}

function detalleDe(clave: string): string {
  return `${clave}-detalle`;
}
