import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { NOMBRES_ROL, Sede } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import { FechaPipe, hoy } from '../../shared/fechas';
import {
  CodigoPrograma,
  NOMBRES_PROGRAMA,
  nombreCompleto,
  RUTA_PROGRAMA,
} from '../pacientes/pacientes.models';

export type TipoTurno = 'CONTROL_UPCM' | 'PROXIMO_TURNO_SF' | 'DERIVACION';

/** Un turno cargado que todavía no pasó. */
export interface Turno {
  tipo: TipoTurno;
  /** "U", "F" o "D" y un número. */
  id: string;
  pacienteId: number;
  nombre: string;
  apellido: string | null;
  dni: string | null;
  sede: Sede;
  programa: CodigoPrograma;
  /** Solo en las derivaciones. */
  profesion: string | null;
  fecha: string;
}

/** Un paciente de UPCM con 2 atenciones o más que en la última no tiene el próximo control. */
export interface SinProximoControl {
  pacienteId: number;
  nombre: string;
  apellido: string | null;
  dni: string | null;
  sede: Sede;
  /** Qué número de atención fue la última. */
  atenciones: number;
  ultimaAtencion: string | null;
}

export interface Turnos {
  proximos: Turno[];
  sinProximoControl: SinProximoControl[];
}

export const PLAZOS = [7, 30, 90] as const;

/** Los próximos turnos de las sedes del usuario, y los pacientes de UPCM a los que les falta el próximo control. */
@Component({
  selector: 'app-turnos',
  imports: [FechaPipe, RouterLink],
  templateUrl: './turnos.html',
})
export class TurnosPantalla implements OnInit {
  private readonly http = inject(HttpClient);

  protected readonly datos = signal<Turnos | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly cargando = signal(false);
  protected readonly dias = signal<number>(30);

  protected readonly plazos = PLAZOS;
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly nombreCompleto = nombreCompleto;
  protected readonly variasSedes = inject(AuthService).sedes().length > 1;

  /** Para marcar los de hoy y los de mañana. */
  private readonly hoy = hoy();
  private readonly manana = sumarDia(this.hoy);

  protected readonly proximos = computed(() => this.datos()?.proximos ?? []);

  ngOnInit(): void {
    this.cargar(this.dias());
  }

  protected cambiarPlazo(dias: number): void {
    if (dias === this.dias() || this.cargando()) return;
    this.dias.set(dias);
    this.cargar(dias);
  }

  protected enlace(t: { pacienteId: number }, programa: CodigoPrograma): (string | number)[] {
    return ['/pacientes', RUTA_PROGRAMA[programa], t.pacienteId];
  }

  protected que(t: Turno): string {
    if (t.tipo === 'CONTROL_UPCM') return 'Próximo control de UPCM';
    if (t.tipo === 'PROXIMO_TURNO_SF') return 'Próximo turno de Salud Familiar';
    return `${t.profesion} (derivación de ${NOMBRES_PROGRAMA[t.programa]})`;
  }

  protected cuando(t: Turno): 'Hoy' | 'Mañana' | null {
    const dia = t.fecha.slice(0, 10);
    if (dia === this.hoy) return 'Hoy';
    return dia === this.manana ? 'Mañana' : null;
  }

  private cargar(dias: number): void {
    this.cargando.set(true);
    this.error.set(null);
    this.http.get<Turnos>('/api/turnos', { params: { dias } }).subscribe({
      next: (datos) => {
        this.datos.set(datos);
        this.cargando.set(false);
      },
      error: (e: HttpErrorResponse) => {
        this.error.set(mensajeDeError(e));
        this.cargando.set(false);
      },
    });
  }
}

/** "2026-12-31" → "2027-01-01", sin pasar por la zona horaria. */
export function sumarDia(fecha: string): string {
  const [a, m, d] = fecha.split('-').map(Number);
  const f = new Date(Date.UTC(a, m - 1, d + 1));
  return f.toISOString().slice(0, 10);
}
