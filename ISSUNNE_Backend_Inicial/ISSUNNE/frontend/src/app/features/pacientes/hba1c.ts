import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { finalize, Observable } from 'rxjs';

import { mensajeDeError } from '../../shared/errores';
import { FechaPipe } from '../../shared/fechas';
import { mostrarNumero } from '../../shared/numeros';
import { ESTADOS_HBA1C, GuardarMetaHbA1c, ProgramaFicha } from './ficha.models';
import { FichaService } from './ficha.service';

/** Los mismos límites que la meta de la sede. */
const MINIMO = 3;
const MAXIMO = 25;

/**
 * La HbA1c de un paciente de UPCM: contra qué meta se compara, cuándo toca repetirla y su meta propia, si la guía
 * indica otra por la edad, otras enfermedades o el riesgo de hipoglucemia.
 */
@Component({
  selector: 'app-hba1c',
  imports: [FechaPipe, ReactiveFormsModule],
  templateUrl: './hba1c.html',
})
export class HbA1c {
  private readonly servicio = inject(FichaService);

  readonly pacienteId = input.required<number>();
  readonly programa = input.required<ProgramaFicha>();
  readonly cambio = output<ProgramaFicha>();

  protected readonly abierto = signal<'formulario' | 'quitar' | null>(null);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly errores = signal<Record<string, string>>({});
  protected readonly aviso = signal<string | null>(null);

  protected readonly form = new FormGroup({
    valor: new FormControl('', { nonNullable: true }),
    motivo: new FormControl('', { nonNullable: true }),
  });

  protected readonly estados = ESTADOS_HBA1C;
  protected readonly mostrarNumero = mostrarNumero;
  protected readonly control = computed(() => this.programa().hbA1c);
  protected readonly prefijo = computed(() => `v${this.programa().vinculoId}-hba1c`);

  protected abrir(que: 'formulario' | 'quitar' | null): void {
    const c = this.control();
    this.form.setValue({
      valor: c?.propia ? mostrarNumero(c.meta) : '',
      motivo: c?.propia ? (c.motivo ?? '') : '',
    });
    this.error.set(null);
    this.errores.set({});
    this.aviso.set(null);
    this.abierto.set(que);
  }

  protected guardar(): void {
    const { valor, motivo } = this.form.getRawValue();
    const numero = leerNumero(valor);
    const errores: Record<string, string> = {};
    if (!valor.trim()) errores['valor'] = 'Indicá la meta.';
    else if (numero === null) errores['valor'] = 'Escribí solo el número, por ejemplo 7,5.';
    else if (numero < MINIMO || numero > MAXIMO)
      errores['valor'] = `Tiene que estar entre ${MINIMO} y ${MAXIMO} %.`;
    if (!motivo.trim())
      errores['motivo'] =
        'Indicá por qué tiene otra meta: la edad, otras enfermedades, el riesgo de hipoglucemia...';
    this.errores.set(errores);
    if (Object.keys(errores).length > 0) {
      this.error.set('Revisá los campos marcados.');
      return;
    }
    this.enviar({ valor: numero, motivo: motivo.trim() }, 'Se guardó la meta propia de HbA1c.');
  }

  protected quitar(): void {
    this.enviar({ valor: null, motivo: null }, 'Ahora vale la meta de HbA1c de la sede.');
  }

  private enviar(meta: GuardarMetaHbA1c, aviso: string): void {
    if (this.guardando()) return;
    this.guardando.set(true);
    this.error.set(null);
    const pedido: Observable<ProgramaFicha> = this.servicio.guardarMetaHbA1c(
      this.pacienteId(),
      this.programa().vinculoId,
      meta,
    );
    pedido.pipe(finalize(() => this.guardando.set(false))).subscribe({
      next: (programa) => {
        this.abierto.set(null);
        this.aviso.set(aviso);
        this.cambio.emit(programa);
      },
      error: (e: HttpErrorResponse) => {
        this.errores.set(e.error?.errores ?? {});
        this.error.set(mensajeDeError(e));
      },
    });
  }
}

/** Acepta "7", "7,5" y "7.5". Null si no es un número. */
export function leerNumero(texto: string): number | null {
  const limpio = texto.trim().replace(',', '.');
  return /^\d+(\.\d+)?$/.test(limpio) ? Number(limpio) : null;
}
