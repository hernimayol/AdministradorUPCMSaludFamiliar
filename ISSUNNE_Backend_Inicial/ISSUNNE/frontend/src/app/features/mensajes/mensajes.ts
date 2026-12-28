import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { NOMBRES_ROL, Sede } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { Avatar } from '../../shared/avatar';
import { mensajeDeError } from '../../shared/errores';
import { mostrarFechaYHora } from '../auditoria/auditoria.models';
import { ConversacionDetalle, hace, LARGO_MENSAJE, Mensaje } from './mensajes.models';
import { MensajesService } from './mensajes.service';

/** Cada cuánto se buscan mensajes nuevos con la conversación abierta. */
export const CADA_CONVERSACION = 30_000;

/**
 * La conversación de una sede con los administradores generales. El administrador general elige la sede; el de una
 * sede ve directamente la suya.
 */
@Component({
  selector: 'app-mensajes',
  imports: [Avatar, ReactiveFormsModule],
  templateUrl: './mensajes.html',
  styleUrl: './mensajes.scss',
})
export class MensajesPantalla {
  private readonly servicio = inject(MensajesService);
  private readonly router = inject(Router);
  private readonly lista = viewChild<ElementRef<HTMLElement>>('lista');

  /** Viene de la dirección: /mensajes?sede=CHACO. */
  readonly sede = input<string>();

  protected readonly sedes = inject(AuthService).sedes();
  protected readonly nombresSede = NOMBRES_ROL;
  protected readonly largo = LARGO_MENSAJE;
  protected readonly hace = hace;
  protected readonly mostrarFechaYHora = mostrarFechaYHora;

  protected readonly resumen = this.servicio.resumen;
  protected readonly actual = computed<Sede>(() => {
    const pedida = this.sede()?.toUpperCase();
    return this.sedes.find((s) => s === pedida) ?? this.sedes[0];
  });
  protected readonly conversacion = signal<ConversacionDetalle | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly errorAlEnviar = signal<string | null>(null);
  protected readonly enviando = signal(false);
  protected readonly cargandoAnteriores = signal(false);

  protected readonly texto = new FormControl('', {
    nonNullable: true,
    validators: [Validators.maxLength(LARGO_MENSAJE)],
  });
  protected readonly escrito = signal('');

  constructor() {
    this.texto.valueChanges.subscribe((v) => this.escrito.set(v));
    effect(() => {
      const sede = this.actual();
      untracked(() => {
        this.conversacion.set(null);
        this.error.set(null);
        this.cargar(sede, true);
      });
    });
    const intervalo = setInterval(() => this.cargar(this.actual(), false), CADA_CONVERSACION);
    inject(DestroyRef).onDestroy(() => clearInterval(intervalo));
  }

  protected elegir(sede: Sede): void {
    void this.router.navigate(['/mensajes'], { queryParams: { sede } });
  }

  protected noLeidosDe(sede: Sede): number {
    return this.resumen()?.conversaciones.find((c) => c.sede === sede)?.noLeidos ?? 0;
  }

  /** Un mensaje lleva el nombre si el anterior es de otra persona. */
  protected conNombre(i: number): boolean {
    const mensajes = this.conversacion()!.mensajes;
    return i === 0 || mensajes[i - 1].usuarioId !== mensajes[i].usuarioId;
  }

  protected verAnteriores(): void {
    const c = this.conversacion();
    if (!c?.anteriores || this.cargandoAnteriores()) return;
    this.cargandoAnteriores.set(true);
    this.servicio.ver(c.sede, c.anteriores).subscribe({
      next: (viejos) => {
        this.conversacion.update((actual) =>
          actual && actual.sede === viejos.sede
            ? {
                ...actual,
                mensajes: [...viejos.mensajes, ...actual.mensajes],
                anteriores: viejos.anteriores,
              }
            : actual,
        );
        this.cargandoAnteriores.set(false);
      },
      error: (e: HttpErrorResponse) => {
        this.error.set(mensajeDeError(e));
        this.cargandoAnteriores.set(false);
      },
    });
  }

  protected enviar(): void {
    const texto = this.texto.value.trim();
    if (!texto || this.texto.invalid || this.enviando()) return;
    const sede = this.actual();
    this.enviando.set(true);
    this.errorAlEnviar.set(null);
    this.servicio.enviar(sede, texto).subscribe({
      next: (nuevo) => {
        this.agregar(sede, [nuevo]);
        this.texto.reset();
        this.enviando.set(false);
        this.servicio.listar().subscribe({ error: () => undefined });
      },
      error: (e: HttpErrorResponse) => {
        this.errorAlEnviar.set(mensajeDeError(e));
        this.enviando.set(false);
      },
    });
  }

  /** Ctrl+Enter (o Cmd+Enter) envía; Enter solo hace un renglón nuevo. */
  protected alTeclear(evento: KeyboardEvent): void {
    if (evento.key === 'Enter' && (evento.ctrlKey || evento.metaKey)) {
      evento.preventDefault();
      this.enviar();
    }
  }

  /** La primera vez muestra la conversación; después solo agrega lo nuevo. */
  private cargar(sede: Sede, primera: boolean): void {
    this.servicio.ver(sede).subscribe({
      next: (c) => {
        if (sede !== this.actual()) return;
        if (primera || !this.conversacion()) {
          this.conversacion.set(c);
          this.bajar();
        } else this.agregar(sede, c.mensajes);
        // Al verla, la API la dio por leída: se actualiza el sobre de la barra.
        this.servicio.listar().subscribe({ error: () => undefined });
      },
      error: (e: HttpErrorResponse) => {
        if (primera) this.error.set(mensajeDeError(e));
      },
    });
  }

  private agregar(sede: Sede, mensajes: Mensaje[]): void {
    const actual = this.conversacion();
    if (!actual || actual.sede !== sede) return;
    const nuevos = mensajes.filter((m) => !actual.mensajes.some((x) => x.id === m.id));
    if (nuevos.length === 0) return;
    this.conversacion.set({
      ...actual,
      mensajes: [...actual.mensajes, ...nuevos].sort((a, b) => a.id - b.id),
    });
    this.bajar();
  }

  /** Muestra el último mensaje. */
  private bajar(): void {
    setTimeout(() => {
      const lista = this.lista()?.nativeElement;
      if (lista) lista.scrollTop = lista.scrollHeight;
    });
  }
}
