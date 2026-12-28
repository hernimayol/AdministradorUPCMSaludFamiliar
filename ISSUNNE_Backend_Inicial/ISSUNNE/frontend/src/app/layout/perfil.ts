import { Component, computed, ElementRef, inject, signal, viewChild } from '@angular/core';
import { Router } from '@angular/router';

import { NOMBRES_ROL } from '../core/auth/auth.models';
import { AuthService } from '../core/auth/auth.service';
import { Avatar } from '../shared/avatar';

/** El usuario en la barra superior: sus datos, su contraseña, lo que hizo en el sistema y cerrar la sesión. */
@Component({
  selector: 'app-perfil',
  imports: [Avatar],
  templateUrl: './perfil.html',
  styleUrls: ['../shared/panel-barra.scss', './perfil.scss'],
  host: {
    class: 'position-relative',
    '(document:click)': 'alTocarAfuera($event)',
    '(document:keydown.escape)': 'cerrar(true)',
  },
})
export class Perfil {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly elemento = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly boton = viewChild.required<ElementRef<HTMLButtonElement>>('boton');

  protected readonly abierta = signal(false);
  protected readonly usuario = this.auth.usuario;
  protected readonly roles = computed(() =>
    (this.usuario()?.roles ?? []).map((rol) => NOMBRES_ROL[rol] ?? rol).join(', '),
  );
  /** Con la contraseña provisoria, la API no responde nada más. */
  protected readonly provisoria = computed(() => !!this.usuario()?.debeCambiarPassword);

  protected alternar(): void {
    if (this.abierta()) this.cerrar(false);
    else this.abierta.set(true);
  }

  cerrar(devolverFoco: boolean): void {
    if (!this.abierta()) return;
    this.abierta.set(false);
    if (devolverFoco) this.boton().nativeElement.focus();
  }

  protected alTocarAfuera(evento: Event): void {
    if (!this.elemento.nativeElement.contains(evento.target as Node)) this.cerrar(false);
  }

  protected ir(destino: string, evento: Event): void {
    evento.preventDefault();
    this.cerrar(false);
    void this.router.navigateByUrl(destino);
  }

  protected actividad(): string {
    return `/auditoria?usuario=${this.usuario()?.usuarioId ?? ''}`;
  }

  protected salir(): void {
    this.cerrar(false);
    this.auth.cerrarSesion();
  }
}
