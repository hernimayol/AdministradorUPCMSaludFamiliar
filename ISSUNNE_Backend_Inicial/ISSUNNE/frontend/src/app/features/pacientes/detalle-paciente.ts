import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { mensajeDeError } from '../../shared/errores';
import { FechaPipe } from '../../shared/fechas';
import { nombreCompleto, Paciente } from './pacientes.models';
import { PacientesService } from './pacientes.service';

@Component({
  selector: 'app-detalle-paciente',
  imports: [FechaPipe, RouterLink],
  templateUrl: './detalle-paciente.html',
})
export class DetallePaciente implements OnInit {
  private readonly servicio = inject(PacientesService);

  /** Viene de la ruta: /pacientes/:id. */
  readonly id = input.required<string>();

  protected readonly paciente = signal<Paciente | null>(null);
  protected readonly error = signal<string | null>(null);
  /** El alta navega hasta acá con este dato para mostrar la confirmación. */
  protected readonly aviso: string | null =
    inject(Router).currentNavigation()?.extras.state?.['aviso'] ?? null;
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly nombreCompleto = nombreCompleto;

  ngOnInit(): void {
    this.servicio.obtener(this.id()).subscribe({
      next: (paciente) => this.paciente.set(paciente),
      error: (e: HttpErrorResponse) =>
        this.error.set(
          e.status === 404 ? 'No se encontró el paciente en tu sede.' : mensajeDeError(e),
        ),
    });
  }
}
