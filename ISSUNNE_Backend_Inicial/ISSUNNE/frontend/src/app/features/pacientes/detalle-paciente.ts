import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';

import { mensajeDeError } from '../../shared/errores';
import { FechaPipe } from '../../shared/fechas';
import { EditarDatos } from './editar-datos';
import { FichaPrograma } from './ficha-programa';
import { ColumnasFicha, Ficha, ProgramaFicha } from './ficha.models';
import { FichaService } from './ficha.service';
import {
  CodigoPrograma,
  nombreCompleto,
  NOMBRES_PROGRAMA,
  PROGRAMAS,
  RUTA_PROGRAMA,
} from './pacientes.models';

/**
 * La ficha del paciente: sus datos personales y lo que tiene cargado en un programa.
 * Cada programa se ve por separado, desde su submódulo. Sin programa (por ejemplo, desde la auditoría),
 * se muestra el único que tiene, o se pregunta cuál ver.
 */
@Component({
  selector: 'app-detalle-paciente',
  imports: [EditarDatos, FechaPipe, FichaPrograma, RouterLink],
  templateUrl: './detalle-paciente.html',
})
export class DetallePaciente implements OnInit {
  private readonly servicio = inject(FichaService);

  /** Viene de la ruta: /pacientes/:id. */
  readonly id = input.required<string>();
  /** Viene de la ruta del submódulo. */
  readonly programa = input<CodigoPrograma>();

  protected readonly ficha = signal<Ficha | null>(null);
  protected readonly columnas = signal<ColumnasFicha | null>(null);
  protected readonly error = signal<string | null>(null);
  /** El alta navega hasta acá con este dato para mostrar la confirmación. */
  protected readonly aviso = signal<string | null>(
    inject(Router).currentNavigation()?.extras.state?.['aviso'] ?? null,
  );
  protected readonly editando = signal(false);
  protected readonly nombreCompleto = nombreCompleto;
  protected readonly nombresPrograma = NOMBRES_PROGRAMA;
  protected readonly rutaPrograma = RUTA_PROGRAMA;

  /** Los programas en los que está, en las sedes del usuario. */
  protected readonly codigos = computed(() =>
    PROGRAMAS.filter((c) => this.ficha()?.programas.some((p) => p.codigo === c)),
  );
  protected readonly elegido = computed<CodigoPrograma | null>(() => {
    const codigos = this.codigos();
    return this.programa() ?? (codigos.length === 1 ? codigos[0] : null);
  });
  protected readonly visibles = computed(
    () => this.ficha()?.programas.filter((p) => p.codigo === this.elegido()) ?? [],
  );
  protected readonly otros = computed(() => this.codigos().filter((c) => c !== this.elegido()));
  protected readonly volver = computed(() => {
    const elegido = this.elegido();
    return elegido ? ['/pacientes', RUTA_PROGRAMA[elegido]] : ['/pacientes'];
  });

  ngOnInit(): void {
    forkJoin([this.servicio.obtener(this.id()), this.servicio.columnas()]).subscribe({
      next: ([ficha, columnas]) => {
        this.columnas.set(columnas);
        this.ficha.set(ficha);
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(
          e.status === 404 ? 'No se encontró el paciente en tu sede.' : mensajeDeError(e),
        ),
    });
  }

  protected editar(): void {
    this.aviso.set(null);
    this.editando.set(true);
  }

  protected datosGuardados(): void {
    this.servicio.obtener(this.id()).subscribe({
      next: (nueva) => {
        // Los programas quedan como estaban: puede haber algo a medio cargar.
        this.ficha.update((f) => ({ ...nueva, programas: f?.programas ?? nueva.programas }));
        this.editando.set(false);
        this.aviso.set('Se guardaron los datos personales.');
      },
      error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
    });
  }

  protected actualizar(programa: ProgramaFicha): void {
    this.ficha.update(
      (f) =>
        f && {
          ...f,
          programas: f.programas.map((p) => (p.vinculoId === programa.vinculoId ? programa : p)),
        },
    );
  }
}
