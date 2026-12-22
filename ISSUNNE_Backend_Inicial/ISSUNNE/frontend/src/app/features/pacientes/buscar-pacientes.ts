import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, EMPTY, Subject, switchMap, tap } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import {
  CodigoPrograma,
  nombreCompleto,
  NOMBRES_PROGRAMA,
  Paciente,
  porSede,
} from './pacientes.models';
import { MAXIMO_RESULTADOS, PacientesService } from './pacientes.service';

@Component({
  selector: 'app-buscar-pacientes',
  imports: [RouterLink],
  templateUrl: './buscar-pacientes.html',
})
export class BuscarPacientes implements OnInit {
  private readonly servicio = inject(PacientesService);
  private readonly busquedas = new Subject<string>();

  /** Viene de la ruta: cada programa es un submódulo. */
  readonly programa = input.required<CodigoPrograma>();

  protected readonly textoInicial = signal('');
  protected readonly nombrePrograma = computed(() => NOMBRES_PROGRAMA[this.programa()]);
  protected readonly buscando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly pacientes = signal<Paciente[] | null>(null);

  protected readonly maximo = MAXIMO_RESULTADOS;
  protected readonly nombreCompleto = nombreCompleto;
  /** En la lista, solo el programa de este submódulo. */
  protected readonly porSede = (p: Paciente) =>
    porSede({ ...p, programas: p.programas.filter((x) => x.codigo === this.programa()) });
  protected readonly nombresPrograma = NOMBRES_PROGRAMA;
  protected readonly nombresSede = NOMBRES_ROL;
  /** Con una sola sede, no hace falta indicarla en cada paciente. */
  protected readonly variasSedes = inject(AuthService).sedes().length > 1;

  constructor() {
    this.busquedas
      .pipe(
        tap(() => {
          this.buscando.set(true);
          this.error.set(null);
        }),
        // Si se busca de nuevo antes de tener respuesta, se descarta el pedido anterior.
        switchMap((texto) =>
          this.servicio.buscar(texto, this.programa()).pipe(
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

  ngOnInit(): void {
    this.textoInicial.set(this.servicio.ultimaBusqueda(this.programa()));
    this.busquedas.next(this.textoInicial());
  }

  protected buscar(evento: Event, texto: string): void {
    evento.preventDefault();
    this.busquedas.next(texto);
  }
}
