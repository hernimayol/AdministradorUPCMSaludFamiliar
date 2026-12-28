import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Rol } from '../../core/auth/auth.models';
import { ControlHbA1c } from '../pacientes/ficha.models';
import { HbA1cPendiente, HbA1cPendientes } from './hba1c-pendientes';

const control = (otros: Partial<ControlHbA1c>): ControlHbA1c => ({
  meta: 7,
  metaSede: 7,
  propia: false,
  motivo: null,
  ultima: 7.8,
  fecha: '2026-06-01T00:00:00',
  alIngreso: false,
  enMeta: false,
  cadaMeses: 3,
  proxima: '2026-09-01T00:00:00',
  estado: 'VENCIDA',
  ...otros,
});

const LISTA: HbA1cPendiente[] = [
  {
    pacienteId: 7,
    vinculoId: 3,
    nombre: 'Ana',
    apellido: 'Prueba',
    dni: '30111222',
    sede: 'CORRIENTES',
    control: control({}),
  },
  {
    pacienteId: 8,
    vinculoId: 5,
    nombre: 'Luis',
    apellido: null,
    dni: null,
    sede: 'CHACO',
    control: control({
      estado: 'PROXIMA',
      meta: 8,
      propia: true,
      ultima: 7.5,
      enMeta: true,
      cadaMeses: 6,
      fecha: '2026-07-10T00:00:00',
      proxima: '2027-01-10T00:00:00',
    }),
  },
  {
    pacienteId: 9,
    vinculoId: 6,
    nombre: 'Eva',
    apellido: 'Sin',
    dni: '20333444',
    sede: 'CORRIENTES',
    control: control({
      estado: 'SIN_DATO',
      ultima: null,
      fecha: null,
      proxima: null,
      enMeta: null,
    }),
  },
];

describe('HbA1c para repetir', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<HbA1cPendientes>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ');
  /** Cada fila, con las celdas separadas por " | ". */
  const filas = () =>
    [...raiz().querySelectorAll('tbody tr')].map((f) =>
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

  async function abrir(roles: Rol[], respuesta: HbA1cPendiente[] | 'error' = LISTA) {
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
    fixture = TestBed.createComponent(HbA1cPendientes);
    await fixture.whenStable();
    const pedido = http.expectOne('/api/hba1c/pendientes');
    if (respuesta === 'error') pedido.flush(null, { status: 500, statusText: 'Error' });
    else pedido.flush(respuesta);
    await fixture.whenStable();
  }

  beforeEach(() => sessionStorage.clear());
  afterEach(() => http.verify());

  it('muestra la lista en el orden de la API, con la sede si ve las dos', async () => {
    await abrir(['ADMINISTRADOR']);
    expect(texto()).toContain('3 pacientes');
    expect(filas()).toEqual([
      'Prueba, Ana | 30111222 | Corrientes | 7,8 % 01/06/2026 | < 7 % | Vencida 01/09/2026',
      'Luis | — | Chaco | 7,5 % 10/07/2026 | < 8 % propia | Vence pronto 10/01/2027',
      'Sin, Eva | 20333444 | Corrientes | Nunca | < 7 % | Sin dato',
    ]);
    const enlace = raiz().querySelector<HTMLAnchorElement>('tbody a')!;
    expect(enlace.getAttribute('href')).toBe('/pacientes/upcm/7');
  });

  it('sin la columna de sede si ve una sola', async () => {
    await abrir(['CORRIENTES']);
    expect(raiz().querySelector('thead')!.textContent).not.toContain('Sede');
    expect(filas()[0]).toBe(
      'Prueba, Ana | 30111222 | 7,8 % 01/06/2026 | < 7 % | Vencida 01/09/2026',
    );
  });

  it('filtra por estado, con la cantidad de cada uno', async () => {
    await abrir(['CORRIENTES']);
    const botones = () => [...raiz().querySelectorAll<HTMLButtonElement>('[role=group] button')];
    expect(botones().map((b) => b.textContent!.trim())).toEqual([
      'Todas (3)',
      'Vencidas (1)',
      'Vencen pronto (1)',
      'Sin dato (1)',
    ]);
    botones()[2].click();
    await fixture.whenStable();
    expect(botones()[2].getAttribute('aria-pressed')).toBe('true');
    expect(filas().length).toBe(1);
    expect(filas()[0]).toContain('Luis');
    expect(texto()).toContain('1 paciente');
  });

  it('avisa cuando no hay ninguno', async () => {
    await abrir(['CORRIENTES'], []);
    expect(texto()).toContain('No hay pacientes con la HbA1c para repetir.');
    expect(raiz().querySelector('table')).toBeNull();
  });

  it('muestra el error si no se pudo cargar', async () => {
    await abrir(['CORRIENTES'], 'error');
    expect(raiz().querySelector('[role=alert]')!.textContent).toContain('No se pudo conectar');
  });
});
