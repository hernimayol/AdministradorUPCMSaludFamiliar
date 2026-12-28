import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { Rol, Sesion } from './core/auth/auth.models';

const CLAVE = 'issunne.sesion';

function sesion(roles: Rol[], minutos = 60): Sesion {
  return {
    token: 'token-de-prueba',
    expira: new Date(Date.now() + minutos * 60_000).toISOString(),
    usuario: {
      usuarioId: 1,
      nombre: 'Ana',
      email: 'ana@prueba.local',
      activo: true,
      debeCambiarPassword: false,
      roles,
    },
  };
}

describe('Sesión y acceso', () => {
  let http: HttpTestingController;

  /** Arranca la aplicación con la sesión indicada y abre la ruta. */
  async function abrir(ruta: string, guardada?: Sesion) {
    if (guardada) sessionStorage.setItem(CLAVE, JSON.stringify(guardada));
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(ruta);
    return harness;
  }

  const url = () => TestBed.inject(Router).url;

  async function completarLogin(harness: RouterTestingHarness) {
    const raiz = harness.fixture.nativeElement as HTMLElement;
    for (const [id, valor] of [
      ['email', 'ana@prueba.local'],
      ['password', 'secreta'],
    ]) {
      const campo = raiz.querySelector<HTMLInputElement>(`#${id}`)!;
      campo.value = valor;
      campo.dispatchEvent(new Event('input'));
    }
    raiz.querySelector('form')!.dispatchEvent(new Event('submit'));
    return http.expectOne('/api/auth/login');
  }

  beforeEach(() => sessionStorage.clear());

  it('sin sesión lleva al login y recuerda la página', async () => {
    await abrir('/pacientes');
    expect(url()).toBe('/login?volver=%2Fpacientes%2Fupcm');
  });

  it('una sesión vencida no sirve', async () => {
    await abrir('/', sesion(['CORRIENTES'], -1));
    expect(url()).toContain('/login');
  });

  it('un login correcto guarda la sesión y vuelve a la página pedida', async () => {
    const harness = await abrir('/login?volver=%2Fpacientes%2Fupcm');
    const pedido = await completarLogin(harness);
    expect(pedido.request.headers.has('Authorization')).toBe(false);
    pedido.flush(sesion(['CORRIENTES']));
    await vi.waitFor(() => expect(url()).toBe('/pacientes/upcm'));
    expect(sessionStorage.getItem(CLAVE)).toContain('token-de-prueba');
  });

  it('no acepta volver a otro sitio', async () => {
    const harness = await abrir('/login?volver=%2F%2Fotro-sitio.com');
    (await completarLogin(harness)).flush(sesion(['CORRIENTES']));
    await vi.waitFor(() => expect(url()).toBe('/'));
  });

  it('un login incorrecto muestra el mensaje de la API', async () => {
    const harness = await abrir('/login');
    (await completarLogin(harness)).flush(
      { mensaje: 'Email o contraseña incorrectos.' },
      { status: 401, statusText: 'Unauthorized' },
    );
    await harness.fixture.whenStable();
    const alerta = harness.fixture.nativeElement.querySelector('[role=alert]');
    expect(alerta.textContent).toContain('Email o contraseña incorrectos.');
    expect(url()).toBe('/login');
  });

  it('envía el token a la API y, si responde 401, vuelve al login', async () => {
    await abrir('/pacientes', sesion(['CORRIENTES']));
    const pedido = http.expectOne('/api/auth/yo');
    expect(pedido.request.headers.get('Authorization')).toBe('Bearer token-de-prueba');
    pedido.flush(null, { status: 401, statusText: 'Unauthorized' });
    await vi.waitFor(() => expect(url()).toBe('/login?volver=%2Fpacientes%2Fupcm&vencida=1'));
    expect(sessionStorage.getItem(CLAVE)).toBeNull();
  });

  it.each<[Rol, string, string]>([
    ['CORRIENTES', '/usuarios', '/'],
    ['ADMINISTRADOR', '/pacientes', '/pacientes/upcm'],
    ['ADMINISTRADOR', '/usuarios', '/usuarios'],
    ['CHACO', '/pacientes', '/pacientes/upcm'],
  ])('%s abre %s y termina en %s', async (rol, ruta, destino) => {
    await abrir(ruta, sesion([rol]));
    expect(url()).toBe(destino);
  });

  it('el menú muestra solo las opciones del rol', async () => {
    const harness = await abrir('/', sesion(['CORRIENTES']));
    const opciones = [
      ...harness.fixture.nativeElement.querySelectorAll('.sb-sidenav .nav-link'),
    ].map((enlace) => enlace.textContent.trim());
    expect(opciones).toEqual([
      'Inicio',
      'Pacientes',
      'Gráficos',
      'Turnos',
      'HbA1c para repetir',
      'Metas',
      'Estudios y atenciones',
      'Importar y exportar',
      'Auditoría',
      'Mi contraseña',
    ]);
  });
});
