import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from '../../app.routes';
import { authInterceptor } from '../../core/auth/auth.interceptor';
import { Rol, Sesion } from '../../core/auth/auth.models';

function sesion(token: string, rol: Rol = 'CORRIENTES', provisoria = false): Sesion {
  return {
    token,
    expira: new Date(Date.now() + 3_600_000).toISOString(),
    usuario: {
      usuarioId: 1,
      nombre: 'Ana',
      email: 'ana@prueba.local',
      activo: true,
      debeCambiarPassword: provisoria,
      roles: [rol],
    },
  };
}

describe('Mi contraseña', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  const raiz = () => harness.fixture.nativeElement as HTMLElement;
  const url = () => TestBed.inject(Router).url;
  const alerta = () => raiz().querySelector('[role=alert]')?.textContent ?? '';
  const menu = () =>
    [...raiz().querySelectorAll('.sb-sidenav .nav-link')].map((e) => e.textContent?.trim());
  const campo = (id: string) => raiz().querySelector<HTMLInputElement>(`#${id}`)!;

  async function abrir(rol?: Rol, provisoria = false, ruta = '/mi-contrasena') {
    sessionStorage.setItem('issunne.sesion', JSON.stringify(sesion('viejo', rol, provisoria)));
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(ruta);
  }

  async function enviar(actual: string, nueva: string, repetida: string) {
    for (const [id, valor] of Object.entries({ actual, nueva, repetida })) {
      campo(id).value = valor;
      campo(id).dispatchEvent(new Event('input'));
    }
    raiz().querySelector('form')!.dispatchEvent(new Event('submit'));
    await harness.fixture.whenStable();
  }

  beforeEach(() => sessionStorage.clear());

  it.each<Rol>(['ADMINISTRADOR', 'CHACO', 'CORRIENTES'])('%s puede abrirla', async (rol) => {
    await abrir(rol);
    expect(url()).toBe('/mi-contrasena');
  });

  it.each<[Rol, string]>([
    ['CORRIENTES', '/'],
    ['CORRIENTES', '/pacientes'],
    ['CORRIENTES', '/pacientes/5'],
    ['ADMINISTRADOR', '/usuarios/nuevo'],
  ])('con la contraseña provisoria, %s abre %s y termina acá', async (rol, ruta) => {
    await abrir(rol, true, ruta);
    expect(url()).toBe('/mi-contrasena');
    expect(menu()).toEqual(['Mi contraseña']);
    expect(raiz().textContent).toContain('Tu contraseña es provisoria');
  });

  it('al cambiar la provisoria se habilita el resto', async () => {
    await abrir('CORRIENTES', true);
    await enviar('Provisoria-1', 'Nueva-Clave-2', 'Nueva-Clave-2');
    http.expectOne('/api/auth/password').flush(sesion('nuevo'));
    await harness.fixture.whenStable();
    expect(raiz().textContent).not.toContain('Tu contraseña es provisoria');
    expect(menu()).toEqual([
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
    await harness.navigateByUrl('/pacientes');
    expect(url()).toBe('/pacientes/upcm');
  });

  it('cambia la contraseña y sigue con la sesión nueva', async () => {
    await abrir();
    await enviar('Actual-Clave-1', 'Nueva-Clave-2', 'Nueva-Clave-2');
    const pedido = http.expectOne('/api/auth/password');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({
      passwordActual: 'Actual-Clave-1',
      passwordNueva: 'Nueva-Clave-2',
    });
    pedido.flush(sesion('nuevo'));
    await harness.fixture.whenStable();
    expect(raiz().querySelector('[role=status]')!.textContent).toContain('Se cambió tu contraseña');
    expect(['actual', 'nueva', 'repetida'].map((id) => campo(id).value)).toEqual(['', '', '']);
    expect(raiz().querySelector('.is-invalid')).toBeNull();
    expect(JSON.parse(sessionStorage.getItem('issunne.sesion')!).token).toBe('nuevo');
    expect(url()).toBe('/mi-contrasena');
  });

  it.each([
    ['sin la actual', '', 'Nueva-Clave-2', 'Nueva-Clave-2', 'actual'],
    ['débil', 'Actual-Clave-1', 'debil', 'debil', 'nueva'],
    ['sin coincidir', 'Actual-Clave-1', 'Nueva-Clave-2', 'Nueva-Clave-3', 'repetida'],
  ])('no la envía %s', async (_, actual, nueva, repetida, marcado) => {
    await abrir();
    await enviar(actual, nueva, repetida);
    http.expectNone('/api/auth/password');
    expect([...raiz().querySelectorAll('.is-invalid')].map((c) => c.id)).toEqual([marcado]);
  });

  it('no la envía si es igual a la actual', async () => {
    await abrir();
    await enviar('Actual-Clave-1', 'Actual-Clave-1', 'Actual-Clave-1');
    http.expectNone('/api/auth/password');
    expect(alerta()).toContain('distinta de la actual');
  });

  it('si la actual es incorrecta, muestra el mensaje y no cierra la sesión', async () => {
    await abrir();
    await enviar('Otra-Clave-1', 'Nueva-Clave-2', 'Nueva-Clave-2');
    http
      .expectOne('/api/auth/password')
      .flush(
        { mensaje: 'La contraseña actual no es correcta.' },
        { status: 400, statusText: 'Bad Request' },
      );
    await harness.fixture.whenStable();
    expect(alerta()).toContain('La contraseña actual no es correcta.');
    expect(JSON.parse(sessionStorage.getItem('issunne.sesion')!).token).toBe('viejo');
  });
});
