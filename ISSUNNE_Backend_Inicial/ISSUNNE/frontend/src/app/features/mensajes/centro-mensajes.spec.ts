import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { CADA_MENSAJES, CentroMensajes } from './centro-mensajes';
import { Mensaje, Mensajes, hace } from './mensajes.models';

@Component({ template: '' })
class Vacia {}

const mensaje = (otros: Partial<Mensaje> = {}): Mensaje => ({
  id: 5,
  fecha: new Date(Date.now() - 3 * 3_600_000).toISOString(),
  usuarioId: 2,
  autor: 'Carla Sede',
  deGeneral: false,
  propio: false,
  texto: 'Necesitamos dar de alta un estudio nuevo',
  ...otros,
});

const GENERAL: Mensajes = {
  noLeidos: 2,
  conversaciones: [
    { sede: 'CORRIENTES', nombre: 'Corrientes', noLeidos: 2, ultimo: mensaje() },
    { sede: 'CHACO', nombre: 'Chaco', noLeidos: 0, ultimo: null },
  ],
};

describe('Centro de mensajes', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<CentroMensajes>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ').trim();
  const sobre = () => raiz().querySelector<HTMLButtonElement>('button')!;
  const lista = () => http.expectOne('/api/mensajes');

  async function crear(datos: Mensajes = GENERAL) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'mensajes', component: Vacia }]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CentroMensajes);
    document.body.appendChild(fixture.nativeElement);
    await fixture.whenStable();
    lista().flush(datos);
    await fixture.whenStable();
  }

  async function abrir(datos: Mensajes = GENERAL) {
    sobre().click();
    await fixture.whenStable();
    lista().flush(datos);
    await fixture.whenStable();
  }

  afterEach(() => {
    http.verify();
    fixture.nativeElement.remove();
    vi.useRealTimers();
  });

  it('muestra cuántos hay sin leer', async () => {
    await crear();
    expect(raiz().querySelector('.contador')!.textContent!.trim()).toBe('2');
    expect(sobre().getAttribute('aria-label')).toBe('Mensajes, 2 sin leer');
  });

  it('el general ve una fila por sede, con el último mensaje', async () => {
    await crear();
    await abrir();
    const filas = [...raiz().querySelectorAll('li')].map((l) =>
      l.textContent!.replace(/\s+/g, ' ').trim(),
    );
    expect(filas[0]).toBe(
      'CSCorrientes Necesitamos dar de alta un estudio nuevo Carla Sede · hace 3 h · 2 nuevos',
    );
    expect(filas[1]).toBe('CHChaco Todavía no hay mensajes. Escribí el primero.');
    expect(raiz().querySelector('li .no-leida')).not.toBeNull();
    expect(texto()).toContain('2 sin leer');
  });

  it('una sede ve su conversación con los generales, y lo propio dice "Vos"', async () => {
    const sede: Mensajes = {
      noLeidos: 0,
      conversaciones: [
        {
          sede: 'CHACO',
          nombre: 'Chaco',
          noLeidos: 0,
          ultimo: mensaje({ propio: true, autor: 'Yo' }),
        },
      ],
    };
    await crear(sede);
    expect(raiz().querySelector('.contador')).toBeNull();
    await abrir(sede);
    expect(raiz().querySelector('li')!.textContent!.replace(/\s+/g, ' ')).toContain(
      'Administradores generales Vos: Necesitamos dar de alta un estudio nuevo Vos · hace 3 h',
    );
  });

  it('al tocar una conversación la abre y cierra la lista', async () => {
    await crear();
    await abrir();
    const enlace = raiz().querySelector<HTMLAnchorElement>('li a')!;
    expect(enlace.getAttribute('href')).toBe('/mensajes?sede=CORRIENTES');
    enlace.click();
    await fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/mensajes?sede=CORRIENTES');
    expect(raiz().querySelector('#panel-mensajes')).toBeNull();
  });

  it('"Ver todos los mensajes" abre la pantalla', async () => {
    await crear();
    await abrir();
    raiz().querySelector<HTMLAnchorElement>('footer a')!.click();
    await fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/mensajes');
  });

  it('se cierra con Escape y devuelve el foco', async () => {
    await crear();
    await abrir();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    await fixture.whenStable();
    expect(raiz().querySelector('#panel-mensajes')).toBeNull();
    expect(document.activeElement).toBe(sobre());
  });

  it('vuelve a preguntar cada minuto, y deja de hacerlo al cerrar la sesión', async () => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    await crear();
    vi.advanceTimersByTime(CADA_MENSAJES);
    lista().flush({ ...GENERAL, noLeidos: 3 });
    await fixture.whenStable();
    expect(sobre().getAttribute('aria-label')).toBe('Mensajes, 3 sin leer');
    fixture.destroy();
    vi.advanceTimersByTime(CADA_MENSAJES);
    http.expectNone('/api/mensajes');
  });

  it('dice cuánto hace', () => {
    const ahora = new Date('2026-12-28T15:00:00Z');
    expect(hace('2026-12-28T14:59:40Z', ahora)).toBe('ahora');
    expect(hace('2026-12-28T14:55:00Z', ahora)).toBe('hace 5 min');
    expect(hace('2026-12-28T12:00:00Z', ahora)).toBe('hace 3 h');
    expect(hace('2026-12-27T12:00:00Z', ahora)).toBe('ayer');
    expect(hace('2026-12-24T12:00:00Z', ahora)).toBe('hace 4 días');
    expect(hace('2026-12-01T12:00:00Z', ahora)).toBe('01/12/2026');
  });
});
