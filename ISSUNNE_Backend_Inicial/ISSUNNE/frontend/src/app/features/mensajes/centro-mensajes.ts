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

import { Avatar } from '../../shared/avatar';
import { Conversacion, hace } from './mensajes.models';
import { MensajesService } from './mensajes.service';

/** Cada cuánto se vuelve a preguntar si hay mensajes nuevos. */
export const CADA_MENSAJES = 60_000;

/** El sobre de la barra superior: cuántos mensajes hay sin leer, y el último de cada conversación. */
@Component({
  selector: 'app-centro-mensajes',
  imports: [Avatar],
  templateUrl: './centro-mensajes.html',
  styleUrls: ['../../shared/panel-barra.scss', './centro-mensajes.scss'],
  host: {
    class: 'position-relative',
    '(document:click)': 'alTocarAfuera($event)',
    '(document:keydown.escape)': 'cerrar(true)',
  },
})
export class CentroMensajes {
  private readonly servicio = inject(MensajesService);
  private readonly router = inject(Router);
  private readonly elemento = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly boton = viewChild.required<ElementRef<HTMLButtonElement>>('boton');

  protected readonly datos = this.servicio.resumen;
  protected readonly abierta = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly noLeidos = computed(() => this.datos()?.noLeidos ?? 0);
  protected readonly etiqueta = computed(() => {
    const n = this.noLeidos();
    return n === 0 ? 'Mensajes' : `Mensajes, ${n} sin leer`;
  });
  protected readonly hace = hace;

  constructor() {
    this.cargar();
    const intervalo = setInterval(() => this.cargar(), CADA_MENSAJES);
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

  /** Quién escribe del otro lado: los generales, para una sede; la sede, para un general. */
  protected titulo(c: Conversacion): string {
    return this.datos()!.conversaciones.length > 1 ? c.nombre : 'Administradores generales';
  }

  protected ir(destino: string, evento: Event): void {
    evento.preventDefault();
    this.cerrar(false);
    void this.router.navigateByUrl(destino);
  }

  protected enlace(c: Conversacion): string {
    return `/mensajes?sede=${c.sede}`;
  }

  private cargar(): void {
    this.servicio.listar().subscribe({
      next: () => this.error.set(null),
      error: () => this.error.set('No se pudieron cargar los mensajes.'),
    });
  }
}
