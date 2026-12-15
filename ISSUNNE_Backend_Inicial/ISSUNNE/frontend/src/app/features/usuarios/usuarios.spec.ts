import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from '../../app.routes';
import { authInterceptor } from '../../core/auth/auth.interceptor';
import { Usuario } from '../../core/auth/auth.models';

const ADMIN: Usuario = {
  usuarioId: 1,
  nombre: 'Admin',
  email: 'admin@prueba.local',
  activo: true,
  debeCambiarPassword: false,
  roles: ['ADMINISTRADOR'],
};
const ANA: Usuario = {
  usuarioId: 2,
  nombre: 'Ana',
  email: 'ana@prueba.local',
  activo: true,
  debeCambiarPassword: false,
  roles: ['CORRIENTES'],
};

describe('Usuarios', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  const raiz = () => harness.fixture.nativeElement as HTMLElement;
  const url = () => TestBed.inject(Router).url;
  const alerta = () => raiz().querySelector('[role=alert]')?.textContent ?? '';

  async function abrir(ruta: string) {
    sessionStorage.setItem(
      'issunne.sesion',
      JSON.stringify({
        token: 't',
        expira: new Date(Date.now() + 3_600_000).toISOString(),
        usuario: ADMIN,
      }),
    );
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

  async function abrirLista() {
    await abrir('/usuarios');
    http.expectOne('/api/usuarios').flush([ADMIN, ANA]);
    await harness.fixture.whenStable();
  }

  /** Busca por el nombre accesible (aria-label) o por el texto del botón. */
  function boton(nombre: string): HTMLButtonElement | undefined {
    return [...raiz().querySelectorAll('button')].find(
      (b) => (b.getAttribute('aria-label') ?? b.textContent?.trim()) === nombre,
    );
  }

  async function clic(elemento: HTMLElement | null | undefined) {
    elemento!.click();
    await harness.fixture.whenStable();
  }

  function escribir(id: string, valor: string) {
    const campo = raiz().querySelector<HTMLInputElement>(`#${id}`)!;
    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
  }

  beforeEach(() => sessionStorage.clear());

  it('cambia los roles de otro usuario', async () => {
    await abrirLista();
    await clic(boton('Cambiar roles de Ana'));
    expect(boton('Guardar roles')!.disabled).toBe(true);
    await clic(raiz().querySelector<HTMLElement>('#rol-2-CHACO'));
    await clic(boton('Guardar roles'));
    const pedido = http.expectOne('/api/usuarios/2/roles');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ roles: ['CORRIENTES', 'CHACO'] });
    pedido.flush({ ...ANA, roles: ['CHACO', 'CORRIENTES'] });
    await harness.fixture.whenStable();
    expect(raiz().querySelector('[role=status]')!.textContent).toContain('roles de Ana');
    expect(raiz().querySelector('tbody')!.textContent).toContain('Chaco');
    expect(url()).toBe('/usuarios');
  });

  it('no deja guardar sin roles', async () => {
    await abrirLista();
    await clic(boton('Cambiar roles de Ana'));
    await clic(raiz().querySelector<HTMLElement>('#rol-2-CORRIENTES'));
    expect(boton('Guardar roles')!.disabled).toBe(true);
  });

  it('el administrador no puede desactivarse ni quitarse el rol, y al cambiar sus roles vuelve a entrar', async () => {
    await abrirLista();
    expect(boton('Desactivar a Admin')).toBeUndefined();
    await clic(boton('Cambiar roles de Admin'));
    expect(raiz().querySelector<HTMLInputElement>('#rol-1-ADMINISTRADOR')!.disabled).toBe(true);
    await clic(raiz().querySelector<HTMLElement>('#rol-1-CORRIENTES'));
    await clic(boton('Guardar roles'));
    http
      .expectOne('/api/usuarios/1/roles')
      .flush({ ...ADMIN, roles: ['ADMINISTRADOR', 'CORRIENTES'] });
    await vi.waitFor(() => expect(url()).toContain('/login'));
    expect(sessionStorage.length).toBe(0);
  });

  it('pide confirmar antes de desactivar', async () => {
    await abrirLista();
    await clic(boton('Desactivar a Ana'));
    http.expectNone('/api/usuarios/2/estado');
    await clic(boton('Sí, desactivar'));
    const pedido = http.expectOne('/api/usuarios/2/estado');
    expect(pedido.request.body).toEqual({ activo: false });
    pedido.flush({ ...ANA, activo: false });
    await harness.fixture.whenStable();
    expect(raiz().querySelector('tbody')!.textContent).toContain('Desactivado');
    expect(boton('Activar a Ana')).toBeDefined();
  });

  it('restablece la contraseña de otro usuario', async () => {
    await abrirLista();
    expect(boton('Restablecer la contraseña de Admin')).toBeUndefined();
    await clic(boton('Restablecer la contraseña de Ana'));
    escribir('clave', 'debil');
    await clic(boton('Restablecer contraseña'));
    http.expectNone('/api/usuarios/2/password');
    expect(raiz().querySelector('#clave')!.classList).toContain('is-invalid');

    escribir('clave', 'Nueva-Clave-2');
    await clic(boton('Restablecer contraseña'));
    const pedido = http.expectOne('/api/usuarios/2/password');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ passwordNueva: 'Nueva-Clave-2' });
    pedido.flush(null, { status: 204, statusText: 'No Content' });
    await harness.fixture.whenStable();
    expect(raiz().querySelector('[role=status]')!.textContent).toContain('contraseña de Ana');
    expect(raiz().querySelector('tbody')!.textContent).toContain('ana@prueba.local');

    // Al volver a abrirlo no queda la contraseña anterior.
    await clic(boton('Restablecer la contraseña de Ana'));
    expect(raiz().querySelector<HTMLInputElement>('#clave')!.value).toBe('');
  });

  it('crea un usuario y vuelve a la lista con el aviso', async () => {
    await abrir('/usuarios/nuevo');
    escribir('nombre', ' Sol ');
    escribir('email', 'sol@prueba.local');
    escribir('password', 'Prueba-Clave-1');
    await clic(raiz().querySelector<HTMLElement>('#rol-CORRIENTES'));
    await clic(boton('Crear usuario'));
    const pedido = http.expectOne('/api/usuarios');
    expect(pedido.request.body).toEqual({
      nombre: 'Sol',
      email: 'sol@prueba.local',
      password: 'Prueba-Clave-1',
      roles: ['CORRIENTES'],
    });
    pedido.flush({ ...ANA, usuarioId: 3, nombre: 'Sol' });
    await vi.waitFor(() => expect(url()).toBe('/usuarios'));
    await harness.fixture.whenStable();
    expect(raiz().querySelector('[role=status]')!.textContent).toContain('Se creó el usuario Sol');
  });

  it.each(['Corta-1', 'sin-mayuscula-1', 'SIN-MINUSCULA-1', 'Sin-Numero-x', 'SinSimbolo123'])(
    'no envía la contraseña débil %s',
    async (clave) => {
      await abrir('/usuarios/nuevo');
      escribir('nombre', 'Sol');
      escribir('email', 'sol@prueba.local');
      escribir('password', clave);
      await clic(raiz().querySelector<HTMLElement>('#rol-CORRIENTES'));
      await clic(boton('Crear usuario'));
      http.expectNone('/api/usuarios');
      expect(raiz().querySelector('#password')!.classList).toContain('is-invalid');
    },
  );

  it('traduce el error de email repetido', async () => {
    await abrir('/usuarios/nuevo');
    escribir('nombre', 'Ana');
    escribir('email', 'ana@prueba.local');
    escribir('password', 'Prueba-Clave-1');
    await clic(raiz().querySelector<HTMLElement>('#rol-CORRIENTES'));
    await clic(boton('Crear usuario'));
    http.expectOne('/api/usuarios').flush(
      {
        mensaje: 'No se pudo guardar el usuario.',
        errores: ["Email 'ana@prueba.local' is already taken."],
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await harness.fixture.whenStable();
    expect(alerta()).toContain('Ya existe un usuario con ese email.');
  });
});
