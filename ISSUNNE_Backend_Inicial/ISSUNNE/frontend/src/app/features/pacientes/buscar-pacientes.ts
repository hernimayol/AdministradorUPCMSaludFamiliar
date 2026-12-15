import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, EMPTY, startWith, Subject, switchMap, tap } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { mensajeDeError } from '../../shared/errores';
import { nombreCompleto, Paciente } from './pacientes.models';
import { MAXIMO_RESULTADOS, PacientesService } from './pacientes.service';

@Component({
  selector: 'app-buscar-pacientes',
  imports: [RouterLink],
  templateUrl: './buscar-pacientes.html',
})
export class BuscarPacientes {
  private readonly servicio = inject(PacientesService);
  private readonly busquedas = new Subject<string>();

  protected readonly textoInicial = this.servicio.ultimaBusqueda;
  protected readonly buscando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly pacientes = signal<Paciente[] | null>(null);

  protected readonly maximo = MAXIMO_RESULTADOS;
  protected readonly nombreCompleto = nombreCompleto;
  /** Nombres cortos: los completos no entran en la tabla en un celular. */
  protected readonly nombres = NOMBRES_ROL;

  constructor() {
    this.busquedas
      .pipe(
        startWith(this.textoInicial),
        tap(() => {
          this.buscando.set(true);
          this.error.set(null);
        }),
        // Si se busca de nuevo antes de tener respuesta, se descarta el pedido anterior.
        switchMap((texto) =>
          this.servicio.buscar(texto).pipe(
            catchError((e: HttpErrorResponse) => {
              this.buscando.set(false);
              this.pacientes.set(null);
              this.error.set(mensajeDeError(e));
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((pacientes) => {
        this.buscando.set(false);
        this.pacientes.set(pacientes);
      });
  }

  protected buscar(evento: Event, texto: string): void {
    evento.preventDefault();
    this.busquedas.next(texto);
  }
}
