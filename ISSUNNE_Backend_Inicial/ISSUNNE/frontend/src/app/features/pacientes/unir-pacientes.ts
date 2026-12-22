import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import { FechaPipe } from '../../shared/fechas';
import { Ficha } from './ficha.models';
import { FichaService } from './ficha.service';
import {
  CodigoPrograma,
  nombreCompleto,
  NOMBRES_PROGRAMA,
  Paciente,
  ProgramaPaciente,
  ProgramaUnido,
  RUTA_PROGRAMA,
  Union,
} from './pacientes.models';
import { MAXIMO_RESULTADOS, PacientesService } from './pacientes.service';

type Persona = Paciente | Ficha;

/** Junta dos fichas de la misma persona: se busca la repetida, se revisa qué va a pasar y se confirma. */
@Component({
  selector: 'app-unir-pacientes',
  imports: [FechaPipe, RouterLink],
  templateUrl: './unir-pacientes.html',
})
export class UnirPacientes implements OnInit {
  private readonly servicio = inject(PacientesService);
  private readonly fichas = inject(FichaService);
  private readonly router = inject(Router);

  /** Viene de la ruta: /pacientes/:id/unir. */
  readonly id = input.required<string>();
  /** El submódulo desde el que se abrió: se vuelve a él. Busca en los dos programas. */
  readonly programa = input.required<CodigoPrograma>();
  protected readonly ruta = computed(() => ['/pacientes', RUTA_PROGRAMA[this.programa()]]);

  protected readonly queda = signal<Persona | null>(null);
  protected readonly otra = signal<Persona | null>(null);
  protected readonly encontrados = signal<Paciente[] | null>(null);
  protected readonly union = signal<Union | null>(null);
  protected readonly confirmado = signal(false);
  protected readonly ocupado = signal<'buscando' | 'revisando' | 'uniendo' | null>(null);
  protected readonly error = signal<string | null>(null);

  protected readonly maximo = MAXIMO_RESULTADOS;
  protected readonly nombreCompleto = nombreCompleto;
  protected readonly nombresPrograma = NOMBRES_PROGRAMA;
  protected readonly variasSedes = inject(AuthService).sedes().length > 1;

  ngOnInit(): void {
    this.fichas.obtener(this.id()).subscribe({
      next: (ficha) => {
        this.queda.set(ficha);
        // Lo más probable es que la repetida tenga el mismo apellido.
        this.buscar(ficha.apellido ?? ficha.nombre);
      },
      error: (e: HttpErrorResponse) =>
        this.error.set(
          e.status === 404 ? 'No se encontró el paciente en tu sede.' : mensajeDeError(e),
        ),
    });
  }

  protected buscar(texto: string): void {
    if (this.ocupado() || !texto.trim()) return;
    this.empezar('buscando');
    this.encontrados.set(null);
    this.servicio
      .buscar(texto)
      .pipe(finalize(() => this.ocupado.set(null)))
      .subscribe({
        next: (lista) => this.encontrados.set(lista),
        error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
      });
  }

  protected elegir(otra: Persona): void {
    this.revisar(this.queda()!, otra);
  }

  protected intercambiar(): void {
    this.revisar(this.otra()!, this.queda()!);
  }

  protected elegirOtra(): void {
    // Si se habían intercambiado, vuelve a quedar la ficha desde la que se entró.
    if (String(this.queda()!.pacienteId) !== this.id()) this.queda.set(this.otra());
    this.otra.set(null);
    this.union.set(null);
    this.error.set(null);
  }

  protected unir(): void {
    const [queda, otra] = [this.queda()!, this.otra()!];
    if (this.ocupado() || !this.confirmado()) return;
    this.empezar('uniendo');
    this.servicio
      .unir(queda.pacienteId, otra.pacienteId)
      .pipe(finalize(() => this.ocupado.set(null)))
      .subscribe({
        next: () =>
          this.router.navigate([...this.ruta(), queda.pacienteId], {
            replaceUrl: true,
            state: { aviso: 'Se unieron las dos fichas. Esta es la que quedó.' },
          }),
        error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
      });
  }

  /** "UPCM", o "UPCM (Chaco)" para quien ve las dos sedes. */
  protected nombreDe(p: Pick<ProgramaPaciente, 'codigo' | 'sede'>): string {
    return NOMBRES_PROGRAMA[p.codigo] + (this.variasSedes ? ` (${NOMBRES_ROL[p.sede]})` : '');
  }

  protected programas(p: Persona): string {
    return p.programas.map((x) => this.nombreDe(x)).join(', ');
  }

  /** "3 atenciones y 1 gasto". */
  protected cantidades(p: ProgramaUnido): string {
    const partes = [
      contar(p.atenciones, 'atención', 'atenciones'),
      contar(p.gastos, 'gasto', 'gastos'),
      contar(p.derivaciones, 'derivación', 'derivaciones'),
    ].filter((x) => x !== null);
    if (partes.length === 0) return 'sin atenciones, gastos ni derivaciones';
    return partes.length === 1 ? partes[0] : `${partes.slice(0, -1).join(', ')} y ${partes.at(-1)}`;
  }

  private revisar(queda: Persona, otra: Persona): void {
    if (this.ocupado()) return;
    this.empezar('revisando');
    this.servicio
      .revisarUnion(queda.pacienteId, otra.pacienteId)
      .pipe(finalize(() => this.ocupado.set(null)))
      .subscribe({
        next: (union) => {
          this.queda.set(queda);
          this.otra.set(otra);
          this.union.set(union);
          this.confirmado.set(false);
        },
        error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
      });
  }

  private empezar(que: 'buscando' | 'revisando' | 'uniendo'): void {
    this.ocupado.set(que);
    this.error.set(null);
  }
}

function contar(n: number, uno: string, varios: string): string | null {
  return n === 0 ? null : `${n} ${n === 1 ? uno : varios}`;
}
