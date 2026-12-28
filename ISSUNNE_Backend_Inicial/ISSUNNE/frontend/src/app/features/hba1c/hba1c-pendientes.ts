import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { NOMBRES_ROL, Sede } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import { FechaPipe } from '../../shared/fechas';
import { mostrarNumero } from '../../shared/numeros';
import { ControlHbA1c, ESTADOS_HBA1C, EstadoHbA1c } from '../pacientes/ficha.models';
import { nombreCompleto } from '../pacientes/pacientes.models';

/** Un paciente de UPCM al que le toca repetir la HbA1c, o que nunca se la hizo. */
export interface HbA1cPendiente {
  pacienteId: number;
  vinculoId: number;
  nombre: string;
  apellido: string | null;
  dni: string | null;
  sede: Sede;
  control: ControlHbA1c;
}

type Filtro = 'TODAS' | EstadoHbA1c;

const FILTROS: { filtro: Filtro; texto: string }[] = [
  { filtro: 'TODAS', texto: 'Todas' },
  { filtro: 'VENCIDA', texto: 'Vencidas' },
  { filtro: 'PROXIMA', texto: 'Vencen pronto' },
  { filtro: 'SIN_DATO', texto: 'Sin dato' },
];

/**
 * Los pacientes de UPCM de las sedes del usuario con la HbA1c vencida, que vence en los próximos 30 días, o con DM2 y
 * sin ninguna. La API los manda ordenados: primero las vencidas, de la más atrasada.
 */
@Component({
  selector: 'app-hba1c-pendientes',
  imports: [FechaPipe, RouterLink],
  templateUrl: './hba1c-pendientes.html',
})
export class HbA1cPendientes implements OnInit {
  private readonly http = inject(HttpClient);

  protected readonly lista = signal<HbA1cPendiente[] | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly filtro = signal<Filtro>('TODAS');

  protected readonly estados = ESTADOS_HBA1C;
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly nombreCompleto = nombreCompleto;
  protected readonly mostrarNumero = mostrarNumero;
  protected readonly variasSedes = inject(AuthService).sedes().length > 1;

  protected readonly filtros = computed(() => {
    const lista = this.lista() ?? [];
    return FILTROS.map((f) => ({
      ...f,
      cantidad:
        f.filtro === 'TODAS'
          ? lista.length
          : lista.filter((p) => p.control.estado === f.filtro).length,
    }));
  });

  protected readonly visibles = computed(() => {
    const filtro = this.filtro();
    return (this.lista() ?? []).filter((p) => filtro === 'TODAS' || p.control.estado === filtro);
  });

  ngOnInit(): void {
    this.http.get<HbA1cPendiente[]>('/api/hba1c/pendientes').subscribe({
      next: (lista) => this.lista.set(lista),
      error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
    });
  }
}
