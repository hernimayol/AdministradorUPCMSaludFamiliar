import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';

import { NOMBRES_ROL, Rol } from '../core/auth/auth.models';
import { AuthService } from '../core/auth/auth.service';
import { CentroMensajes } from '../features/mensajes/centro-mensajes';
import { Notificaciones } from '../features/notificaciones/notificaciones';
import { Perfil } from './perfil';

interface OpcionMenu {
  texto: string;
  ruta: string;
  /** Sin roles: visible para cualquier usuario. */
  roles?: Rol[];
  /** Submódulos: la opción se despliega en lugar de abrir una pantalla. */
  hijos?: { texto: string; ruta: string }[];
}

const POR_PROGRAMA = (ruta: string) => [
  { texto: 'UPCM', ruta: `${ruta}/upcm` },
  { texto: 'Salud Familiar', ruta: `${ruta}/salud-familiar` },
];

const MENU: OpcionMenu[] = [
  { texto: 'Inicio', ruta: '/' },
  {
    texto: 'Pacientes',
    ruta: '/pacientes',
    roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'],
    hijos: POR_PROGRAMA('/pacientes'),
  },
  {
    texto: 'Gráficos',
    ruta: '/graficos',
    roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'],
    hijos: POR_PROGRAMA('/graficos'),
  },
  { texto: 'Turnos', ruta: '/turnos', roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'] },
  {
    texto: 'HbA1c para repetir',
    ruta: '/hba1c',
    roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'],
  },
  { texto: 'Metas', ruta: '/metas', roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'] },
  {
    texto: 'Estudios y atenciones',
    ruta: '/tipos-gasto',
    roles: ['ADMINISTRADOR', 'CORRIENTES', 'CHACO'],
  },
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
  imports: [CentroMensajes, Notificaciones, Perfil, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './layout.html',
  host: { class: 'd-block sb-nav-fixed', '[class.sb-sidenav-toggled]': 'menuAlternado()' },
})
export class Layout {
  protected readonly auth = inject(AuthService);
  /** En escritorio oculta el menú; en el celular lo muestra (así funciona SB Admin). */
  protected readonly menuAlternado = signal(false);
  /** Opciones con submódulos que están desplegadas. */
  protected readonly abiertos = signal<ReadonlySet<string>>(new Set());

  protected readonly menu = computed(() =>
    MENU.filter((opcion) =>
      // Con la contraseña provisoria no se puede abrir nada más.
      this.auth.usuario()?.debeCambiarPassword
        ? opcion.ruta === '/mi-contrasena'
        : !opcion.roles || this.auth.tieneAlgunRol(opcion.roles),
    ),
  );
  /** Con la contraseña provisoria, la API no responde nada más. */
  protected readonly conNotificaciones = computed(
    () => !this.auth.usuario()?.debeCambiarPassword && this.auth.sedes().length > 0,
  );
  protected readonly roles = computed(() =>
    (this.auth.usuario()?.roles ?? []).map((rol) => NOMBRES_ROL[rol] ?? rol).join(', '),
  );

  constructor() {
    // La opción de la pantalla actual se despliega sola.
    const router = inject(Router);
    const desplegarActual = (url: string) => {
      const actual = MENU.find((o) => o.hijos && url.startsWith(o.ruta));
      if (actual) this.abiertos.update((a) => new Set([...a, actual.ruta]));
    };
    desplegarActual(router.url);
    router.events
      .pipe(
        filter((e) => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((e) => desplegarActual(e.urlAfterRedirects));
    // Si un administrador revocó la sesión, la API responde 401 y el interceptor lleva al login.
    // Otros errores (por ejemplo, sin conexión) no impiden seguir con los datos guardados.
    this.auth
      .actualizarUsuario()
      .pipe(takeUntilDestroyed())
      .subscribe({ error: () => undefined });
  }

  protected desplegar(ruta: string): void {
    this.abiertos.update((a) => {
      const nuevos = new Set(a);
      if (!nuevos.delete(ruta)) nuevos.add(ruta);
      return nuevos;
    });
  }

  protected alternarMenu(): void {
    this.menuAlternado.update((valor) => !valor);
  }

  /** En el celular el menú tapa el contenido: se cierra al elegir una opción. */
  protected alElegirOpcion(): void {
    if (window.innerWidth < 992) this.menuAlternado.set(false);
  }
}
