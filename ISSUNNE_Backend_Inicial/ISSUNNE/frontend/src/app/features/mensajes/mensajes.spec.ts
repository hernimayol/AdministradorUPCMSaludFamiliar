import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Rol } from '../../core/auth/auth.models';
import { MensajesPantalla } from './mensajes';
import { ConversacionDetalle, Mensaje, Mensajes } from './mensajes.models';

const mensaje = (id: number, otros: Partial<Mensaje> = {}): Mensaje => ({
  id,
  fecha: new Date(Date.now() - 60 * 60_000).toISOString(),
  usuarioId: 9,
  autor: 'Gustavo General',
  deGeneral: true,
  propio: false,
  texto: `Mensaje ${id}`,
  ...otros,
});

const CORRIENTES: ConversacionDetalle = {
  sede: 'CORRIENTES',
  nombre: 'Corrientes',
  mensajes: [
    mensaje(1),
    mensaje(2),
    mensaje(3, {
      usuarioId: 1,
      autor: 'Ana',
      deGeneral: false,
      propio: true,
      texto: 'Gracias\nlo vemos',
    }),
  ],
  anteriores: null,
};

const RESUMEN: Mensajes = {
  noLeidos: 4,
  conversaciones: [
    { sede: 'CHACO', nombre: 'Chaco', noLeidos: 4, ultimo: null },
    { sede: 'CORRIENTES', nombre: 'Corrientes', noLeidos: 0, ultimo: null },
  ],
};

describe('Mensajes', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<MensajesPantalla>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ');
  const caja = () => raiz().querySelector<HTMLTextAreaElement>('#texto-mensaje')!;
  const enviar = () => raiz().querySelector<HTMLButtonElement>('button[type=submit]')!;

  function escribir(valor: string) {
    caja().value = valor;
    caja().dispatchEvent(new Event('input'));
  }

  async function abrir(rol: Rol, sede?: string, conversacion = CORRIENTES) {
    sessionStorage.setItem(
      'issunne.sesion',
      JSON.stringify({
        token: 't',
        expira: new Date(Date.now() + 3_600_000).toISOString(),
        usuario: { usuarioId: 1, nombre: 'Ana', email: 'a@b.local', activo: true, roles: [rol] },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(MensajesPantalla);
    fixture.componentRef.setInput('sede', sede);
    await fixture.whenStable();
    http.expectOne((r) => r.url === `/api/mensajes/${conversacion.sede}`).flush(conversacion);
    await fixture.whenStable();
    // Al verla, la API la da por leída: se actualiza el resumen.
    http.expectOne('/api/mensajes').flush(RESUMEN);
    await fixture.whenStable();
  }

  beforeEach(() => sessionStorage.clear());
  afterEach(() => http.verify());

  it('una sede ve su conversación: los propios a la derecha, y el nombre cuando cambia quien escribe', async () => {
    await abrir('CORRIENTES');
    expect(raiz().querySelector('nav')).toBeNull();
    expect(raiz().querySelector('h2')!.textContent!.trim()).toBe('Administradores generales');
    const mensajes = [...raiz().querySelectorAll('.mensaje')];
    expect(mensajes.map((m) => m.classList.contains('propio'))).toEqual([false, false, true]);
    expect(mensajes[0].textContent).toContain('Gustavo General');
    expect(mensajes[0].textContent).toContain('Administrador general');
    expect(mensajes[1].textContent).not.toContain('Gustavo General');
    expect(mensajes[1].textContent).toContain('hace 1 h');
    expect(mensajes[2].querySelector('.burbuja')!.textContent).toBe('Gracias\nlo vemos');
  });

  it('envía el mensaje sin espacios de más, lo agrega y vacía la caja', async () => {
    await abrir('CORRIENTES');
    expect(enviar().disabled).toBe(true);
    escribir('  Hola  ');
    await fixture.whenStable();
    expect(texto()).toContain('8 de 2000');
    raiz()
      .querySelector('form')!
      .dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
    const pedido = http.expectOne('/api/mensajes/CORRIENTES');
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toEqual({ texto: 'Hola' });
    pedido.flush(mensaje(4, { propio: true, usuarioId: 1, autor: 'Ana', texto: 'Hola' }));
    await fixture.whenStable();
    http.expectOne('/api/mensajes').flush(RESUMEN);
    await fixture.whenStable();
    expect([...raiz().querySelectorAll('.burbuja')].at(-1)!.textContent).toBe('Hola');
    expect(caja().value).toBe('');
  });

  it('Ctrl+Enter envía, y un error de la API se muestra sin perder lo escrito', async () => {
    await abrir('CORRIENTES');
    escribir('Algo');
    await fixture.whenStable();
    caja().dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', ctrlKey: true }));
    await fixture.whenStable();
    http
      .expectOne('/api/mensajes/CORRIENTES')
      .flush({ mensaje: 'Escribí el mensaje.' }, { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();
    expect(raiz().querySelector('[role=alert]')!.textContent).toContain('Escribí el mensaje.');
    expect(caja().value).toBe('Algo');
  });

  it('el general elige la sede, con los no leídos de cada una', async () => {
    const chaco: ConversacionDetalle = {
      sede: 'CHACO',
      nombre: 'Chaco',
      mensajes: [],
      anteriores: null,
    };
    await abrir('ADMINISTRADOR', 'chaco', chaco);
    const sedes = [...raiz().querySelectorAll<HTMLButtonElement>('nav button')];
    expect(sedes.map((b) => b.textContent!.replace(/\s+/g, ' ').trim())).toEqual([
      'COCorrientes',
      'CHChaco4 sin leer',
    ]);
    expect(sedes[1].getAttribute('aria-current')).toBe('page');
    expect(raiz().querySelector('h2')!.textContent!.trim()).toBe('Chaco');
    expect(texto()).toContain('Todavía no hay mensajes. Escribí el primero.');
  });

  it('trae los mensajes anteriores y los pone arriba', async () => {
    await abrir('CORRIENTES', undefined, { ...CORRIENTES, anteriores: 1 });
    const boton = [...raiz().querySelectorAll('button')].find((b) =>
      b.textContent!.includes('anteriores'),
    )!;
    boton.click();
    const pedido = http.expectOne((r) => r.url === '/api/mensajes/CORRIENTES');
    expect(pedido.request.params.get('antesDe')).toBe('1');
    pedido.flush({
      ...CORRIENTES,
      mensajes: [mensaje(0, { texto: 'El primero' })],
      anteriores: null,
    });
    await fixture.whenStable();
    expect(raiz().querySelector('.burbuja')!.textContent).toBe('El primero');
    expect(
      [...raiz().querySelectorAll('button')].some((b) => b.textContent!.includes('anteriores')),
    ).toBe(false);
  });
});
