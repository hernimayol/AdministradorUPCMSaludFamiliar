import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { finalize, Observable } from 'rxjs';

import { mensajeDeError } from '../../shared/errores';
import { FechaPipe, hoy } from '../../shared/fechas';
import { ProgramaFicha } from './ficha.models';
import { FichaService } from './ficha.service';
import { NOMBRES_PROGRAMA } from './pacientes.models';

/** Da de baja al paciente en un programa, o lo reactiva. Nunca se borran sus datos. */
@Component({
  selector: 'app-baja',
  imports: [FechaPipe, ReactiveFormsModule],
  templateUrl: './baja.html',
})
export class Baja {
  private readonly servicio = inject(FichaService);

  readonly pacienteId = input.required<number>();
  readonly programa = input.required<ProgramaFicha>();
  readonly cambio = output<ProgramaFicha>();

  protected readonly abierto = signal<'formulario' | 'reactivar' | null>(null);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly errores = signal<Record<string, string>>({});
  protected readonly aviso = signal<string | null>(null);

  protected readonly form = new FormGroup({
    fecha: new FormControl('', { nonNullable: true }),
    motivo: new FormControl('', { nonNullable: true }),
  });

  protected readonly hoy = hoy();
  protected readonly nombre = computed(() => NOMBRES_PROGRAMA[this.programa().codigo]);
  protected readonly prefijo = computed(() => `v${this.programa().vinculoId}-baja`);

  protected abrir(que: 'formulario' | 'reactivar' | null): void {
    const baja = this.programa().baja;
    this.form.setValue({
      fecha: baja?.fecha?.slice(0, 10) ?? hoy(),
      motivo: baja?.motivo ?? '',
    });
    this.error.set(null);
    this.errores.set({});
    this.aviso.set(null);
    this.abierto.set(que);
  }

  protected guardar(): void {
    const { fecha, motivo } = this.form.getRawValue();
    const errores: Record<string, string> = {};
    if (!fecha) errores['fecha'] = 'Indicá la fecha de la baja.';
    if (!motivo.trim()) errores['motivo'] = 'Indicá el motivo.';
    this.errores.set(errores);
    if (Object.keys(errores).length > 0) {
      this.error.set('Revisá los campos marcados.');
      return;
    }
    this.enviar(
      this.servicio.darDeBaja(this.pacienteId(), this.programa().vinculoId, {
        fecha,
        motivo: motivo.trim(),
      }),
      this.programa().baja
        ? 'Se guardaron los cambios.'
        : `Se dio de baja al paciente en ${this.nombre()}.`,
    );
  }

  protected reactivar(): void {
    this.enviar(
      this.servicio.reactivar(this.pacienteId(), this.programa().vinculoId),
      `El paciente está activo de nuevo en ${this.nombre()}.`,
    );
  }

  private enviar(pedido: Observable<ProgramaFicha>, aviso: string): void {
    if (this.guardando()) return;
    this.guardando.set(true);
    this.error.set(null);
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
