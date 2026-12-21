import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { NOMBRES_ROL, Rol } from '../core/auth/auth.models';
import { AuthService } from '../core/auth/auth.service';

interface OpcionMenu {
  texto: string;
  ruta: string;
  /** Sin roles: visible para cualquier usuario. */
  roles?: Rol[];
}

const MENU: OpcionMenu[] = [
  { texto: 'Inicio', ruta: '/' },
  { texto: 'Pacientes', ruta: '/pacientes', roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'] },
  { texto: 'Gráficos', ruta: '/graficos', roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'] },
  { texto: 'Metas', ruta: '/metas', roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'] },
  {
    texto: 'Importar y exportar',
    ruta: '/planillas',
    roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'],
  },
  { texto: 'Auditoría', ruta: '/auditoria', roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'] },
  { texto: 'Usuarios', ruta: '/usuarios', roles: ['ADMINISTRADOR'] },
  { texto: 'Mi contraseña', ruta: '/mi-contrasena' },
];

/** Estructura de las pantallas con sesión iniciada: barra superior y menú lateral (SB Admin). */
@Component({
  selector: 'app-layout',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './layout.html',
  host: { class: 'd-block sb-nav-fixed', '[class.sb-sidenav-toggled]': 'menuAlternado()' },
})
export class Layout {
  protected readonly auth = inject(AuthService);
  /** En escritorio oculta el menú; en el celular lo muestra (así funciona SB Admin). */
  protected readonly menuAlternado = signal(false);

  protected readonly menu = computed(() =>
    MENU.filter((opcion) =>
      // Con la contraseña provisoria no se puede abrir nada más.
      this.auth.usuario()?.debeCambiarPassword
        ? opcion.ruta === '/mi-contrasena'
        : !opcion.roles || this.auth.tieneAlgunRol(opcion.roles),
    ),
  );
  protected readonly roles = computed(() =>
    (this.auth.usuario()?.roles ?? []).map((rol) => NOMBRES_ROL[rol] ?? rol).join(', '),
  );

  constructor() {
    // Si un administrador revocó la sesión, la API responde 401 y el interceptor lleva al login.
    // Otros errores (por ejemplo, sin conexión) no impiden seguir con los datos guardados.
    this.auth
      .actualizarUsuario()
      .pipe(takeUntilDestroyed())
      .subscribe({ error: () => undefined });
  }

  protected alternarMenu(): void {
    this.menuAlternado.update((valor) => !valor);
  }

  /** En el celular el menú tapa el contenido: se cierra al elegir una opción. */
  protected alElegirOpcion(): void {
    if (window.innerWidth < 992) this.menuAlternado.set(false);
  }
}
