import { NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { finalize, Observable } from 'rxjs';

import { NOMBRES_ROL, SEDES } from '../../core/auth/auth.models';
import { mensajeDeError } from '../../shared/errores';
import { FechaPipe, hoy } from '../../shared/fechas';
import { Derivacion, ProgramaFicha } from './ficha.models';
import { FichaService } from './ficha.service';
import { CodigoPrograma, NOMBRES_PROGRAMA, PROGRAMAS } from './pacientes.models';

/** A dónde deriva cada programa con más frecuencia. */
const PROFESIONES: Record<CodigoPrograma, string[]> = {
  UPCM: ['Nutrición', 'Psicología', 'Oftalmología', 'Otorrinolaringología', 'Trabajo Social'],
  SALUD_FAMILIAR: [
    'Nutrición',
    'Psicología',
    'Oftalmología',
    'Otorrinolaringología',
    'Odontología',
    'Trabajo Social',
  ],
};

/** A quién se derivó al paciente desde un programa, y si asistió. */
@Component({
  selector: 'app-derivaciones',
  imports: [FechaPipe, NgTemplateOutlet, ReactiveFormsModule],
  templateUrl: './derivaciones.html',
})
export class Derivaciones {
  private readonly servicio = inject(FichaService);

  readonly pacienteId = input.required<number>();
  readonly programa = input.required<ProgramaFicha>();
  readonly cambio = output<ProgramaFicha>();

  /** El formulario abierto. Con id null, es una nueva. */
  protected readonly edicion = signal<{ id: number | null } | null>(null);
  protected readonly porBorrar = signal<number | null>(null);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly errores = signal<Record<string, string>>({});
  protected readonly aviso = signal<string | null>(null);

  protected readonly form = new FormGroup({
    profesion: new FormControl('', { nonNullable: true }),
    fechaTurno: new FormControl('', { nonNullable: true }),
  });

  protected readonly prefijo = computed(() => `v${this.programa().vinculoId}-derivacion`);
  protected readonly nombrePrograma = computed(() => NOMBRES_PROGRAMA[this.programa().codigo]);

  /** Las profesiones más comunes, el otro programa y los dos de la otra sede. Se puede escribir otra. */
  protected readonly sugerencias = computed(() => {
    const { codigo, sede } = this.programa();
    const otraSede = SEDES.filter((s) => s !== sede);
    return [
      ...PROFESIONES[codigo],
      ...PROGRAMAS.filter((p) => p !== codigo).map((p) => NOMBRES_PROGRAMA[p]),
      ...otraSede.flatMap((s) => PROGRAMAS.map((p) => `${NOMBRES_PROGRAMA[p]} ${NOMBRES_ROL[s]}`)),
    ];
  });

  /** Hasta el día del turno no se puede saber si asistió. */
  protected yaPaso(d: Derivacion): boolean {
    return d.fechaTurno.slice(0, 10) <= hoy();
  }

  protected editando(id: number | null): boolean {
    const e = this.edicion();
    return e !== null && e.id === id;
  }

  protected editar(d: Derivacion | null): void {
    this.limpiar();
    this.form.setValue({
      profesion: d?.profesion ?? '',
      fechaTurno: d?.fechaTurno.slice(0, 10) ?? '',
    });
    this.edicion.set({ id: d?.derivacionId ?? null });
  }

  protected cerrar(): void {
    this.limpiar();
    this.edicion.set(null);
  }

  protected preguntarBorrar(id: number | null): void {
    this.cerrar();
    this.porBorrar.set(id);
  }

  protected guardar(actual: Derivacion | null): void {
    const { profesion, fechaTurno } = this.form.getRawValue();
    const errores: Record<string, string> = {};
    if (!profesion.trim()) errores['profesion'] = 'Indicá a quién se deriva.';
    if (!fechaTurno) errores['fechaTurno'] = 'Indicá la fecha del turno.';
    this.errores.set(errores);
    if (Object.keys(errores).length > 0) {
      this.error.set('Revisá los campos marcados.');
      return;
    }
    this.enviar(
      this.servicio.guardarDerivacion(
        this.pacienteId(),
        this.programa().vinculoId,
        actual?.derivacionId ?? null,
        {
          profesion: profesion.trim(),
          fechaTurno,
          // Si el turno pasó a un día futuro, la respuesta anterior ya no vale.
          asistio: fechaTurno > hoy() ? null : (actual?.asistio ?? null),
        },
      ),
      actual ? 'Se guardaron los cambios.' : 'Se cargó la derivación.',
    );
  }

  /** Tocar la respuesta ya marcada la quita, por si fue un error. */
  protected responder(d: Derivacion, asistio: boolean): void {
    const respuesta = d.asistio === asistio ? null : asistio;
    this.cerrar();
    this.enviar(
      this.servicio.guardarDerivacion(
        this.pacienteId(),
        this.programa().vinculoId,
        d.derivacionId,
        { profesion: d.profesion, fechaTurno: d.fechaTurno.slice(0, 10), asistio: respuesta },
      ),
      respuesta === null ? 'Se quitó la respuesta.' : 'Se guardó la respuesta.',
    );
  }

  protected borrar(d: Derivacion): void {
    this.enviar(
      this.servicio.borrarDerivacion(this.pacienteId(), this.programa().vinculoId, d.derivacionId),
      'Se borró la derivación.',
    );
  }

  private enviar(pedido: Observable<ProgramaFicha>, aviso: string): void {
    if (this.guardando()) return;
    this.guardando.set(true);
    this.error.set(null);
    pedido.pipe(finalize(() => this.guardando.set(false))).subscribe({
      next: (programa) => {
        this.cerrar();
        this.aviso.set(aviso);
        this.cambio.emit(programa);
      },
      error: (e: HttpErrorResponse) => {
        this.errores.set(e.error?.errores ?? {});
        this.error.set(mensajeDeError(e));
      },
    });
  }

  private limpiar(): void {
    this.error.set(null);
    this.errores.set({});
    this.aviso.set(null);
    this.porBorrar.set(null);
  }
}
