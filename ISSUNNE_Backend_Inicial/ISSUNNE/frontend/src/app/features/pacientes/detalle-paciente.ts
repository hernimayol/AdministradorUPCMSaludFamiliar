import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';

import { mensajeDeError } from '../../shared/errores';
import { FechaPipe } from '../../shared/fechas';
import { EditarDatos } from './editar-datos';
import { FichaPrograma } from './ficha-programa';
import { ColumnasFicha, Ficha, ProgramaFicha } from './ficha.models';
import { FichaService } from './ficha.service';
import { nombreCompleto } from './pacientes.models';

/** La ficha del paciente: sus datos personales y lo que tiene cargado en cada programa. */
@Component({
  selector: 'app-detalle-paciente',
  imports: [EditarDatos, FechaPipe, FichaPrograma, RouterLink],
  templateUrl: './detalle-paciente.html',
})
export class DetallePaciente implements OnInit {
  private readonly servicio = inject(FichaService);

  /** Viene de la ruta: /pacientes/:id. */
  readonly id = input.required<string>();

  protected readonly ficha = signal<Ficha | null>(null);
  protected readonly columnas = signal<ColumnasFicha | null>(null);
  protected readonly error = signal<string | null>(null);
  /** El alta navega hasta acá con este dato para mostrar la confirmación. */
  protected readonly aviso = signal<string | null>(
    inject(Router).currentNavigation()?.extras.state?.['aviso'] ?? null,
  );
  protected readonly editando = signal(false);
  protected readonly nombreCompleto = nombreCompleto;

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
