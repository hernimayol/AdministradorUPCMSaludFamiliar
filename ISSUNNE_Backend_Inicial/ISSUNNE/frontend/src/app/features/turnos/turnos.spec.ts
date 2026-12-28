import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Rol } from '../../core/auth/auth.models';
import { hoy } from '../../shared/fechas';
import { sumarDia, Turnos, TurnosPantalla } from './turnos';

const HOY = hoy();
const MANANA = sumarDia(HOY);
const dd = (f: string) => f.split('-').reverse().join('/');

const DATOS: Turnos = {
  proximos: [
    {
      tipo: 'DERIVACION',
      id: 'D4',
      pacienteId: 7,
      nombre: 'Ana',
      apellido: 'Prueba',
      dni: '30111222',
      sede: 'CORRIENTES',
      programa: 'UPCM',
      profesion: 'Nutrición',
      fecha: HOY + 'T00:00:00',
    },
    {
      tipo: 'PROXIMO_TURNO_SF',
      id: 'F9',
      pacienteId: 8,
      nombre: 'Luis',
      apellido: null,
      dni: null,
      sede: 'CHACO',
      programa: 'SALUD_FAMILIAR',
      profesion: null,
      fecha: MANANA + 'T00:00:00',
    },
    {
      tipo: 'CONTROL_UPCM',
      id: 'U3',
      pacienteId: 7,
      nombre: 'Ana',
      apellido: 'Prueba',
      dni: '30111222',
      sede: 'CORRIENTES',
      programa: 'UPCM',
      profesion: null,
      fecha: '2099-03-01T00:00:00',
    },
  ],
  sinProximoControl: [
    {
      pacienteId: 9,
      nombre: 'Eva',
      apellido: 'Sin',
      dni: '20333444',
      sede: 'CORRIENTES',
      atenciones: 2,
      ultimaAtencion: '2026-11-20T00:00:00',
    },
  ],
};

describe('Turnos', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<TurnosPantalla>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ');
  /** Las filas de una tabla, con las celdas separadas por " | ". */
  const filas = (tabla: number) =>
    [...raiz().querySelectorAll('table')[tabla].querySelectorAll('tbody tr')].map((f) =>
      [...f.querySelectorAll('td')]
        .map((c) =>
          [...c.childNodes]
            .filter((n) => n.nodeType !== Node.COMMENT_NODE)
            .map((n) => n.textContent!.trim())
            .filter(Boolean)
            .join(' '),
        )
        .join(' | '),
    );
  const responder = async (respuesta: Turnos | 'error', dias = '30') => {
    const pedido = http.expectOne((p) => p.url === '/api/turnos');
    expect(pedido.request.params.get('dias')).toBe(dias);
    if (respuesta === 'error') pedido.flush(null, { status: 500, statusText: 'Error' });
    else pedido.flush(respuesta);
    await fixture.whenStable();
  };

  async function abrir(roles: Rol[], respuesta: Turnos | 'error' = DATOS) {
    sessionStorage.setItem(
      'issunne.sesion',
      JSON.stringify({
        token: 't',
        expira: new Date(Date.now() + 3_600_000).toISOString(),
        usuario: { usuarioId: 1, nombre: 'Ana', email: 'a@b.local', activo: true, roles },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(TurnosPantalla);
    await fixture.whenStable();
    await responder(respuesta);
  }

  beforeEach(() => sessionStorage.clear());
  afterEach(() => http.verify());

  it('muestra los próximos turnos en el orden de la API, marcando los de hoy y mañana', async () => {
    await abrir(['ADMINISTRADOR']);
    expect(texto()).toContain('3 turnos en los próximos 30 días');
    expect(filas(0)).toEqual([
      `${dd(HOY)} Hoy | Prueba, Ana | 30111222 | Corrientes | Nutrición (derivación de UPCM)`,
      `${dd(MANANA)} Mañana | Luis | — | Chaco | Próximo turno de Salud Familiar`,
      '01/03/2099 | Prueba, Ana | 30111222 | Corrientes | Próximo control de UPCM',
    ]);
    const enlaces = [
      ...raiz().querySelectorAll<HTMLAnchorElement>('table')[0].querySelectorAll('a'),
    ];
    expect(enlaces.map((a) => a.getAttribute('href'))).toEqual([
      '/pacientes/upcm/7',
      '/pacientes/salud-familiar/8',
      '/pacientes/upcm/7',
    ]);
  });

  it('muestra los pacientes a los que les falta el próximo control', async () => {
    await abrir(['ADMINISTRADOR']);
    expect(filas(1)).toEqual(['Sin, Eva | 20333444 | Corrientes | 2ª · 20/11/2026']);
    expect(raiz().querySelectorAll('table')[1].querySelector('a')!.getAttribute('href')).toBe(
      '/pacientes/upcm/9',
    );
  });

  it('sin la columna de sede si ve una sola', async () => {
    await abrir(['CORRIENTES']);
    expect(texto()).not.toContain('Sede');
    expect(filas(1)).toEqual(['Sin, Eva | 20333444 | 2ª · 20/11/2026']);
  });

  it('vuelve a pedir los turnos al cambiar el plazo', async () => {
    await abrir(['CORRIENTES']);
    const botones = () => [...raiz().querySelectorAll<HTMLButtonElement>('[role=group] button')];
    expect(botones().map((b) => b.textContent!.trim())).toEqual(['7 días', '30 días', '90 días']);
    expect(botones()[1].getAttribute('aria-pressed')).toBe('true');
    botones()[0].click();
    await fixture.whenStable();
    await responder({ proximos: DATOS.proximos.slice(0, 1), sinProximoControl: [] }, '7');
    expect(botones()[0].getAttribute('aria-pressed')).toBe('true');
    expect(texto()).toContain('1 turno en los próximos 7 días');
    expect(texto()).toContain('Todos tienen el próximo control cargado.');
  });

  it('avisa cuando no hay turnos', async () => {
    await abrir(['CORRIENTES'], { proximos: [], sinProximoControl: [] });
    expect(texto()).toContain('No hay turnos cargados en los próximos 30 días.');
    expect(raiz().querySelector('table')).toBeNull();
  });

  it('muestra el error si no se pudo cargar', async () => {
    await abrir(['CORRIENTES'], 'error');
    expect(raiz().querySelector('[role=alert]')!.textContent).toContain('No se pudo conectar');
  });

  it('suma un día sin pasar por la zona horaria', () => {
    expect(sumarDia('2026-12-31')).toBe('2027-01-01');
    expect(sumarDia('2028-02-28')).toBe('2028-02-29');
  });
});
