import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, Subscription } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mensajeDeError } from '../../shared/errores';
import {
  mostrarFechaYHora,
  mostrarQue,
  OPCIONES,
  PaginaAuditoria,
  RegistroAuditoria,
  UsuarioAuditoria,
  VERBOS,
} from './auditoria.models';

/** Quién cargó, modificó, borró o vio cada dato. La API muestra a cada sede solo lo suyo. */
@Component({
  selector: 'app-auditoria',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './auditoria.html',
})
export class Auditoria {
  private readonly http = inject(HttpClient);

  /** Viene de la dirección: /auditoria?paciente=7. Desde la ficha se llega con este dato. */
  readonly paciente = input<string>();
  /** /auditoria?usuario=3: lo que hizo ese usuario. Desde "Mi actividad" se llega con el propio. */
  readonly usuario = input<string>();

  protected readonly registros = signal<RegistroAuditoria[] | null>(null);
  protected readonly usuarios = signal<UsuarioAuditoria[]>([]);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly siguiente = signal<number | null>(null);
  /** Los filtros de lo que se está mostrando. "Ver más" usa estos, aunque se haya tocado el formulario. */
  private aplicados = new HttpParams();
  private pedido?: Subscription;

  protected readonly form = new FormGroup({
    ver: new FormControl('cambios', { nonNullable: true }),
    usuario: new FormControl('', { nonNullable: true }),
    desde: new FormControl('', { nonNullable: true }),
    hasta: new FormControl('', { nonNullable: true }),
  });

  private readonly auth = inject(AuthService);
  protected readonly variasSedes = this.auth.sedes().length > 1;
  protected readonly opciones = OPCIONES.filter(
    (o) => !o.soloGeneral || this.auth.tieneAlgunRol(['ADMINISTRADOR']),
  );
  protected readonly verbos = VERBOS;
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly mostrarQue = mostrarQue;
  protected readonly mostrarFechaYHora = mostrarFechaYHora;

  protected readonly nombrePaciente = computed(
    () =>
      this.registros()?.find((r) => String(r.pacienteId) === this.paciente())?.sobre ??
      'un paciente',
  );

  constructor() {
    // Si falla, se puede usar la pantalla igual: solo falta el filtro por usuario.
    this.http
      .get<UsuarioAuditoria[]>('/api/auditoria/usuarios')
      .subscribe({ next: (u) => this.usuarios.set(u), error: () => undefined });
    effect(() => {
      // De un paciente interesa todo, también quién lo vio; de un usuario, también lo que vio.
      const usuario = this.usuario() ?? '';
      const ver = this.paciente() || usuario ? 'todo' : 'cambios';
      untracked(() => {
        this.form.reset({ ver, usuario });
        this.registros.set(null);
        this.filtrar();
      });
    });
  }

  protected filtrar(): void {
    const { ver, usuario, desde, hasta } = this.form.getRawValue();
    if (desde && hasta && desde > hasta) {
      this.error.set('La fecha "desde" no puede ser posterior a "hasta".');
      return;
    }
    let filtros = new HttpParams();
    for (const accion of OPCIONES.find((o) => o.codigo === ver)!.acciones)
      filtros = filtros.append('accion', accion);
    if (usuario) filtros = filtros.set('usuarioId', usuario);
    if (desde) filtros = filtros.set('desde', desde);
    if (hasta) filtros = filtros.set('hasta', hasta);
    const paciente = this.paciente();
    if (paciente) filtros = filtros.set('pacienteId', paciente);
    this.aplicados = filtros;
    this.pedir(filtros, []);
  }

  protected verMas(): void {
    this.pedir(this.aplicados.set('antesDe', this.siguiente()!), this.registros() ?? []);
  }

  private pedir(filtros: HttpParams, anteriores: RegistroAuditoria[]): void {
    // Si se filtra dos veces seguidas, vale solo la última.
    this.pedido?.unsubscribe();
    this.cargando.set(true);
    this.error.set(null);
    this.pedido = this.http
      .get<PaginaAuditoria>('/api/auditoria', { params: filtros })
      .pipe(finalize(() => this.cargando.set(false)))
      .subscribe({
        next: (pagina) => {
          this.registros.set([...anteriores, ...pagina.registros]);
          this.siguiente.set(pagina.siguiente);
        },
        error: (e: HttpErrorResponse) => this.error.set(mensajeDeError(e)),
      });
  }
}
