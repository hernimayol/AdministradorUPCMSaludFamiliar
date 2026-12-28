import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { Rol } from '../../core/auth/auth.models';
import { CADA, Notificaciones } from './notificaciones';
import { Notificacion, Notificaciones as Respuesta } from './notificaciones.models';

@Component({ template: '' })
class Vacia {}

const nota = (id: number, otros: Partial<Notificacion> = {}): Notificacion => ({
  id,
  fecha: '2026-12-21T13:42:00Z',
  tipo: 'AUDITORIA_DEPURADA',
  titulo: 'Se borraron registros vencidos de la auditoría',
  mensaje: 'Se borraron 2 registros que pasaron el plazo en que se guardan.',
  enlace: '/auditoria',
  sede: null,
  leida: false,
  ...otros,
});

const DATOS: Respuesta = {
  noLeidas: 2,
  notificaciones: [
    nota(3),
    nota(2, { titulo: 'Aviso de Corrientes', sede: 'CORRIENTES', enlace: null }),
    nota(1, { titulo: 'Uno viejo', leida: true }),
  ],
};

describe('Notificaciones', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<Notificaciones>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ').trim();
  const campana = () => raiz().querySelector<HTMLButtonElement>('button')!;
  const lista = () => http.expectOne('/api/notificaciones');

  function boton(nombre: string): HTMLButtonElement {
    const encontrado = [...raiz().querySelectorAll('button')].find((b) =>
      (b.getAttribute('aria-label') ?? b.textContent!).trim().startsWith(nombre),
    );
    if (!encontrado) throw new Error(`No está el botón ${nombre}`);
    return encontrado;
  }

  async function crear(rol: Rol = 'ADMINISTRADOR', datos: Respuesta | null = DATOS) {
    sessionStorage.setItem(
      'issunne.sesion',
      JSON.stringify({
        token: 't',
        expira: new Date(Date.now() + 3_600_000).toISOString(),
        usuario: { usuarioId: 1, nombre: 'Ana', email: 'a@b.local', activo: true, roles: [rol] },
      }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'auditoria', component: Vacia }]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Notificaciones);
    document.body.appendChild(fixture.nativeElement);
    await fixture.whenStable();
    if (datos) lista().flush(datos);
    await fixture.whenStable();
  }

  /** Al abrir vuelve a preguntar. */
  async function abrir(datos: Respuesta = DATOS) {
    campana().click();
    await fixture.whenStable();
    lista().flush(datos);
    await fixture.whenStable();
  }

  beforeEach(() => sessionStorage.clear());
  afterEach(() => {
    http.verify();
    fixture.nativeElement.remove();
  });

  it('muestra cuántas hay sin leer', async () => {
    await crear();
    expect(campana().getAttribute('aria-label')).toBe('Notificaciones, 2 sin leer');
    expect(raiz().querySelector('.contador')!.textContent!.trim()).toBe('2');
    expect(campana().getAttribute('aria-expanded')).toBe('false');
    expect(raiz().querySelector('#panel-notificaciones')).toBeNull();
  });

  it('sin nada sin leer no muestra el número', async () => {
    await crear('CORRIENTES', { noLeidas: 0, notificaciones: [] });
    expect(campana().getAttribute('aria-label')).toBe('Notificaciones');
    expect(raiz().querySelector('.contador')).toBeNull();
    await abrir({ noLeidas: 0, notificaciones: [] });
    expect(texto()).toContain('No hay notificaciones.');
    expect(texto()).not.toContain('Marcar todas');
  });

  it('al abrirla muestra la lista, con las nuevas marcadas y la sede de cada una', async () => {
    await crear();
    await abrir();
    expect(campana().getAttribute('aria-expanded')).toBe('true');
    const items = [...raiz().querySelectorAll('li')].map((l) =>
      l.textContent!.replace(/\s+/g, ' ').trim(),
    );
    expect(items[0]).toContain('21/12/2026 10:42');
    expect(items[0]).toContain('Nueva');
    expect(items[0]).toContain('Se borraron registros vencidos de la auditoría');
    expect(items[1]).toContain('· Corrientes');
    expect(items[1]).not.toContain('Ver');
    expect(items[2]).not.toContain('Nueva');
    expect(items[2]).not.toContain('Marcar como leída');
  });

  it('cada tipo tiene su ícono y su color, y uno nuevo usa la campana', async () => {
    const datos: Respuesta = {
      noLeidas: 0,
      notificaciones: [
        nota(3, { tipo: 'TURNO_PROXIMO', leida: true }),
        nota(2, { tipo: 'HBA1C_VENCIDAS', leida: true }),
        nota(1, { tipo: 'OTRO_NUEVO', leida: true }),
      ],
    };
    await crear('ADMINISTRADOR', datos);
    await abrir(datos);
    const iconos = [...raiz().querySelectorAll('li .icono')];
    expect(
      iconos.map((i) => [
        i.getAttribute('title'),
        i.classList.contains('bg-primary')
          ? 'primary'
          : i.classList.contains('bg-danger')
            ? 'danger'
            : 'otro',
      ]),
    ).toEqual([
      ['Turno', 'primary'],
      ['HbA1c', 'danger'],
      ['Aviso', 'primary'],
    ]);
    expect(iconos.every((i) => i.querySelectorAll('path').length > 0)).toBe(true);
    // Sin nada sin leer, no está el pie para marcarlas.
    expect(raiz().querySelector('footer')).toBeNull();
  });

  it('una sede no ve el nombre de la sede', async () => {
    await crear('CORRIENTES');
    await abrir();
    expect(texto()).not.toContain('· Corrientes');
  });

  it('marca una como leída, y todas', async () => {
    await crear();
    await abrir();
    boton('Marcar como leída: Aviso de Corrientes').click();
    const una = http.expectOne('/api/notificaciones/leidas');
    expect(una.request.method).toBe('POST');
    expect(una.request.body).toEqual({ ids: [2] });
    una.flush({
      ...DATOS,
      noLeidas: 1,
      notificaciones: DATOS.notificaciones.map((n) => (n.id === 2 ? { ...n, leida: true } : n)),
    });
    await fixture.whenStable();
    expect(campana().getAttribute('aria-label')).toBe('Notificaciones, 1 sin leer');

    boton('Marcar todas como leídas').click();
    const todas = http.expectOne('/api/notificaciones/leidas');
    expect(todas.request.body).toEqual({ ids: null });
    todas.flush({
      noLeidas: 0,
      notificaciones: DATOS.notificaciones.map((n) => ({ ...n, leida: true })),
    });
    await fixture.whenStable();
    expect(raiz().querySelector('.contador')).toBeNull();
    expect(texto()).not.toContain('Nueva');
  });

  it('"Ver" abre la pantalla, la da por leída y cierra la lista', async () => {
    await crear();
    await abrir();
    const enlace = raiz().querySelector<HTMLAnchorElement>('li a')!;
    expect(enlace.getAttribute('href')).toBe('/auditoria');
    enlace.click();
    await fixture.whenStable();
    expect(http.expectOne('/api/notificaciones/leidas').request.body).toEqual({ ids: [3] });
    expect(TestBed.inject(Router).url).toBe('/auditoria');
    expect(raiz().querySelector('#panel-notificaciones')).toBeNull();
  });

  it('se cierra con Escape, que devuelve el foco al botón, o al tocar afuera', async () => {
    await crear();
    await abrir();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await fixture.whenStable();
    expect(raiz().querySelector('#panel-notificaciones')).toBeNull();
    expect(document.activeElement).toBe(campana());

    await abrir();
    raiz().querySelector<HTMLElement>('#panel-notificaciones')!.click();
    await fixture.whenStable();
    expect(raiz().querySelector('#panel-notificaciones')).not.toBeNull();
    document.body.click();
    await fixture.whenStable();
    expect(raiz().querySelector('#panel-notificaciones')).toBeNull();
  });

  it('un error en segundo plano no se muestra; con la lista abierta, sí', async () => {
    await crear('ADMINISTRADOR', null);
    lista().flush(null, { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    expect(texto()).toBe('');
    campana().click();
    await fixture.whenStable();
    lista().flush(null, { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    expect(raiz().querySelector('[role=alert]')!.textContent).toContain(
      'No se pudieron cargar las notificaciones.',
    );
  });

  it('vuelve a preguntar cada 5 minutos', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    try {
      await crear();
      vi.advanceTimersByTime(CADA);
      lista().flush({ ...DATOS, noLeidas: 3 });
      await fixture.whenStable();
      expect(campana().getAttribute('aria-label')).toBe('Notificaciones, 3 sin leer');
      fixture.destroy();
      vi.advanceTimersByTime(CADA);
      http.expectNone('/api/notificaciones');
    } finally {
      vi.useRealTimers();
    }
  });
});
