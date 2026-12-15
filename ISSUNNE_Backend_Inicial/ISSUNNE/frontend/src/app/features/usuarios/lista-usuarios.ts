import { NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize, map, Observable } from 'rxjs';

import { NOMBRES_ROL, Rol, Usuario } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { ClaveNueva, claveValida } from '../../shared/clave-nueva';
import { SelectorRoles } from './selector-roles';
import { mensajeDeErrorDeUsuario, UsuariosService } from './usuarios.service';

/** Qué se está por cambiar, y de qué usuario. Se muestra debajo de su fila. */
interface Panel {
  usuarioId: number;
  tipo: 'roles' | 'estado' | 'clave';
}

@Component({
  selector: 'app-lista-usuarios',
  imports: [ClaveNueva, NgTemplateOutlet, ReactiveFormsModule, RouterLink, SelectorRoles],
  templateUrl: './lista-usuarios.html',
})
export class ListaUsuarios {
  private readonly servicio = inject(UsuariosService);
  private readonly auth = inject(AuthService);

  protected readonly nombres = NOMBRES_ROL;
  protected readonly usuarios = signal<Usuario[] | null>(null);
  protected readonly errorDeCarga = signal<string | null>(null);
  /** Confirmación de lo último que se hizo. El alta de usuario la envía al volver a esta lista. */
  protected readonly aviso = signal<string | null>(
    inject(Router).currentNavigation()?.extras.state?.['aviso'] ?? null,
  );

  protected readonly panel = signal<Panel | null>(null);
  protected readonly roles = signal<Rol[]>([]);
  protected readonly formClave = inject(NonNullableFormBuilder).group({ clave: ['', claveValida] });
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly rolesSinCambios = computed(() => {
    const actuales = this.usuarios()?.find((u) => u.usuarioId === this.panel()?.usuarioId)?.roles;
    const nuevos = this.roles();
    return actuales?.length === nuevos.length && actuales.every((rol) => nuevos.includes(rol));
  });

  constructor() {
    this.servicio.listar().subscribe({
      next: (usuarios) => this.usuarios.set(usuarios),
      error: (e: HttpErrorResponse) => this.errorDeCarga.set(mensajeDeErrorDeUsuario(e)),
    });
  }

  protected esActual(usuario: Usuario): boolean {
    return usuario.usuarioId === this.auth.usuario()?.usuarioId;
  }

  protected abierto(usuario: Usuario, tipo: Panel['tipo']): boolean {
    const panel = this.panel();
    return panel?.usuarioId === usuario.usuarioId && panel.tipo === tipo;
  }

  protected alternar(usuario: Usuario, tipo: Panel['tipo']): void {
    if (this.guardando()) return;
    this.error.set(null);
    this.aviso.set(null);
    this.roles.set(usuario.roles);
    this.formClave.reset();
    this.panel.set(this.abierto(usuario, tipo) ? null : { usuarioId: usuario.usuarioId, tipo });
  }

  protected guardarRoles(usuario: Usuario): void {
    this.guardar(
      this.servicio.cambiarRoles(usuario.usuarioId, this.roles()),
      `Se cambiaron los roles de ${usuario.nombre}.`,
      // La API invalidó también esta sesión: hay que volver a entrar.
      () => this.esActual(usuario) && this.auth.sesionVencida(),
    );
  }

  protected guardarEstado(usuario: Usuario): void {
    this.guardar(
      this.servicio.cambiarEstado(usuario.usuarioId, !usuario.activo),
      usuario.activo ? `Se desactivó a ${usuario.nombre}.` : `Se activó a ${usuario.nombre}.`,
    );
  }

  protected guardarClave(usuario: Usuario): void {
    if (this.formClave.invalid) {
      this.formClave.markAllAsTouched();
      this.error.set('La contraseña no cumple los requisitos.');
      return;
    }
    this.guardar(
      this.servicio
        .restablecerClave(usuario.usuarioId, this.formClave.getRawValue().clave)
        .pipe(map(() => usuario)),
      `Se restableció la contraseña de ${usuario.nombre}. Pasásela en privado.`,
      () => this.formClave.reset(),
    );
  }

  private guardar(pedido: Observable<Usuario>, aviso: string, despues?: () => void): void {
    if (this.guardando()) return;
    this.guardando.set(true);
    this.error.set(null);
    pedido.pipe(finalize(() => this.guardando.set(false))).subscribe({
      next: (nuevo) => {
        this.usuarios.update(
          (lista) => lista?.map((u) => (u.usuarioId === nuevo.usuarioId ? nuevo : u)) ?? null,
        );
        this.panel.set(null);
        this.aviso.set(aviso);
        despues?.();
      },
      error: (e: HttpErrorResponse) => this.error.set(mensajeDeErrorDeUsuario(e)),
    });
  }
}
