import {
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  input,
  signal,
  viewChild,
} from '@angular/core';

import { mostrarNumero, mostrarPesos } from '../../shared/numeros';

export interface Serie {
  nombre: string;
  color: string;
}

export interface Dato {
  /** Texto corto, para el eje. */
  etiqueta: string;
  /** Texto completo, para la tabla y al pasar el mouse. Si falta, se usa el corto. */
  nombre?: string;
  /** Uno por serie. */
  valores: number[];
  /** Qué se escribe al lado de la barra. Si falta, el total. */
  resumen?: string;
}

interface Detalle {
  nombre: string;
  filas: { serie: Serie; valor: string }[];
  total: string | null;
  izquierda: number;
  arriba: number;
}

/**
 * Gráfico de columnas (por mes) o de barras horizontales (por categoría), con las series apiladas.
 * Los valores se ven al pasar el mouse, con el teclado y en una tabla.
 */
@Component({
  selector: 'app-grafico',
  templateUrl: './grafico.html',
  styleUrl: './grafico.scss',
})
export class Grafico {
  readonly tipo = input.required<'columnas' | 'barras'>();
  /** Qué muestra, para la tabla y los lectores de pantalla. */
  readonly titulo = input.required<string>();
  /** Encabezado de la primera columna de la tabla. */
  readonly categoria = input.required<string>();
  readonly series = input.required<Serie[]>();
  readonly datos = input.required<Dato[]>();
  readonly pesos = input(false);

  private readonly marco = viewChild.required<ElementRef<HTMLElement>>('marco');
  private readonly desplazable = viewChild<ElementRef<HTMLElement>>('desplazable');
  protected readonly detalle = signal<Detalle | null>(null);

  protected readonly filas = computed(() =>
    this.datos().map((d) => ({
      ...d,
      nombre: d.nombre ?? d.etiqueta,
      total: d.valores.reduce((suma, v) => suma + v, 0),
    })),
  );
  private readonly mayor = computed(() => Math.max(0, ...this.filas().map((f) => f.total)));
  /** Solo la columna más alta lleva su valor: las demás se leen con el eje. */
  protected readonly destacada = computed(() =>
    this.filas().findIndex((f) => f.total > 0 && f.total === this.mayor()),
  );
  protected readonly marcas = computed(() => marcas(this.mayor()));
  /** Valor que ocupa todo el alto o el ancho. */
  protected readonly tope = computed(() =>
    this.tipo() === 'columnas' ? this.marcas().at(-1)! : this.mayor() || 1,
  );

  constructor() {
    // Si los meses no entran, se empieza por los más recientes.
    afterRenderEffect(() => {
      this.datos();
      const caja = this.desplazable()?.nativeElement;
      if (caja) caja.scrollLeft = caja.scrollWidth;
    });
  }

  protected mostrar(valor: number): string {
    return this.pesos() ? mostrarPesos(valor) : mostrarNumero(valor);
  }

  /** En el eje, los importes grandes van abreviados. Todos de la misma forma. */
  protected marca(valor: number): string {
    const tope = this.tope();
    if (!this.pesos() || tope < 10_000) return this.mostrar(valor);
    if (valor === 0) return '$ 0';
    return tope < 1_000_000
      ? `$ ${mostrarNumero(valor / 1_000)} mil`
      : `$ ${mostrarNumero(valor / 1_000_000)} M`;
  }

  /** Las partes con valor: una en cero no ocupa lugar. */
  protected partes(valores: number[]): { color: string; porcentaje: number }[] {
    return valores
      .map((valor, i) => ({
        color: this.series()[i].color,
        porcentaje: (valor / this.tope()) * 100,
      }))
      .filter((p) => p.porcentaje > 0);
  }

  /** Lo mismo que se ve al pasar el mouse, para los lectores de pantalla. */
  protected descripcion(fila: { nombre: string; valores: number[]; total: number }): string {
    const partes = this.series().map((s, i) => `${s.nombre} ${this.mostrar(fila.valores[i])}`);
    return `${fila.nombre}: ${partes.join(', ')}`;
  }

  protected mostrarDetalle(
    evento: Event,
    fila: { nombre: string; valores: number[]; total: number },
  ): void {
    const marco = this.marco().nativeElement.getBoundingClientRect();
    const marca = (evento.currentTarget as HTMLElement).getBoundingClientRect();
    // Centrado en la columna, sin salirse de la tarjeta.
    const centro = marca.left + marca.width / 2 - marco.left;
    const margen = Math.min(100, marco.width / 2);
    this.detalle.set({
      nombre: fila.nombre,
      filas: this.series().map((serie, i) => ({ serie, valor: this.mostrar(fila.valores[i]) })),
      total: this.series().length > 1 ? this.mostrar(fila.total) : null,
      izquierda: Math.min(Math.max(centro, margen), marco.width - margen),
      arriba: this.tipo() === 'columnas' ? 0 : marca.top - marco.top,
    });
  }
}

/** Marcas del eje en números redondos (1, 2 o 5 por una potencia de 10), hasta 5 intervalos. */
export function marcas(mayor: number): number[] {
  if (mayor <= 0) return [0, 1];
  const bruto = mayor / 5;
  const potencia = 10 ** Math.floor(Math.log10(bruto));
  const factor = [1, 2, 5, 10].find((f) => f * potencia >= bruto * 0.999999) ?? 10;
  const paso = Math.max(1, factor * potencia);
  return Array.from({ length: Math.ceil(mayor / paso - 1e-9) + 1 }, (_, i) => i * paso);
}
