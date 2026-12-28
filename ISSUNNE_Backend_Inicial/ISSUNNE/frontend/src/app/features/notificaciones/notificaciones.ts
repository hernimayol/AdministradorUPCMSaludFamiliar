import {
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';

import { NOMBRES_ROL } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { mostrarFechaYHora } from '../auditoria/auditoria.models';
import { estiloDe, Notificacion, Notificaciones as Respuesta } from './notificaciones.models';
import { NotificacionesService } from './notificaciones.service';

/** Cada cuánto se vuelve a preguntar si hay notificaciones nuevas. */
export const CADA = 5 * 60_000;

/** El botón de la barra superior, con cuántas hay sin leer, y la lista de avisos del sistema. */
@Component({
  selector: 'app-notificaciones',
  templateUrl: './notificaciones.html',
  styleUrls: ['../../shared/panel-barra.scss', './notificaciones.scss'],
  host: {
    class: 'position-relative',
    '(document:click)': 'alTocarAfuera($event)',
    '(document:keydown.escape)': 'cerrar(true)',
  },
})
export class Notificaciones {
  private readonly servicio = inject(NotificacionesService);
  private readonly router = inject(Router);
  private readonly elemento = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly boton = viewChild.required<ElementRef<HTMLButtonElement>>('boton');

  protected readonly datos = signal<Respuesta | null>(null);
  protected readonly abierta = signal(false);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly noLeidas = computed(() => this.datos()?.noLeidas ?? 0);
  protected readonly etiqueta = computed(() => {
    const n = this.noLeidas();
    return n === 0 ? 'Notificaciones' : `Notificaciones, ${n} sin leer`;
  });
  protected readonly variasSedes = inject(AuthService).sedes().length > 1;
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly mostrarFechaYHora = mostrarFechaYHora;
  protected readonly estiloDe = estiloDe;

  constructor() {
    this.cargar();
    const intervalo = setInterval(() => this.cargar(), CADA);
    inject(DestroyRef).onDestroy(() => clearInterval(intervalo));
  }

  protected alternar(): void {
    if (this.abierta()) {
      this.cerrar(false);
      return;
    }
    this.abierta.set(true);
    this.cargar();
  }

  cerrar(devolverFoco: boolean): void {
    if (!this.abierta()) return;
    this.abierta.set(false);
    if (devolverFoco) this.boton().nativeElement.focus();
  }

  protected alTocarAfuera(evento: Event): void {
    if (!this.elemento.nativeElement.contains(evento.target as Node)) this.cerrar(false);
  }

  protected marcar(n: Notificacion): void {
    this.enviar(this.servicio.marcarLeidas([n.id]));
  }

  protected marcarTodas(): void {
    this.enviar(this.servicio.marcarLeidas());
  }

  /** Abre la pantalla del aviso, y lo da por leído. */
  protected ir(n: Notificacion, evento: Event): void {
    evento.preventDefault();
    if (!n.leida) this.marcar(n);
    this.cerrar(false);
    void this.router.navigateByUrl(n.enlace!);
  }

  private cargar(): void {
    this.enviar(this.servicio.listar(), true);
  }

  /** Un error al preguntar en segundo plano no se muestra: solo si la lista está abierta. */
  private enviar(pedido: Observable<Respuesta>, esLectura = false): void {
    if (!esLectura || this.abierta()) this.cargando.set(true);
    pedido.subscribe({
      next: (datos) => {
        this.datos.set(datos);
        this.error.set(null);
        this.cargando.set(false);
      },
      error: () => {
        this.cargando.set(false);
        this.error.set(
          esLectura
            ? 'No se pudieron cargar las notificaciones.'
            : 'No se pudo marcar como leída. Probá de nuevo.',
        );
      },
    });
  }
}
