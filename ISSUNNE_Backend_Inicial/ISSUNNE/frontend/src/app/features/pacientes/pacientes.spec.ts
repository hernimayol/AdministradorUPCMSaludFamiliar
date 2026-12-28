import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from '../../app.routes';
import { authInterceptor } from '../../core/auth/auth.interceptor';
import { Rol } from '../../core/auth/auth.models';
import { FechaPipe, hoy } from '../../shared/fechas';
import { Paciente } from './pacientes.models';

const PACIENTE: Paciente = {
  pacienteId: 7,
  dni: '30111222',
  dniValidado: false,
  nombre: 'Ana',
  apellido: 'Prueba',
  fechaNacimiento: '1980-03-01T00:00:00',
  sexo: null,
  telefono: null,
  email: null,
  programas: [
    {
      codigo: 'UPCM',
      nombre: 'UPCM',
      sede: 'CORRIENTES',
      estado: 'ACTIVO',
      fechaIngreso: '2026-12-01T00:00:00',
    },
  ],
};

describe('Pacientes', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  const raiz = () => harness.fixture.nativeElement as HTMLElement;
  const url = () => TestBed.inject(Router).url;

  async function abrir(ruta: string, roles: Rol[] = ['CORRIENTES']) {
    sessionStorage.setItem(
      'issunne.sesion',
      JSON.stringify({
        token: 't',
        expira: new Date(Date.now() + 3_600_000).toISOString(),
        usuario: {
          usuarioId: 1,
          nombre: 'Ana',
          email: 'a@b.local',
          activo: true,
          debeCambiarPassword: false,
          roles,
        },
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

  /** Responde a la ficha del paciente. Su contenido se prueba en ficha.spec.ts. */
  function abrirFicha() {
    http.expectOne('/api/pacientes/7/ficha').flush({ ...PACIENTE, programas: [] });
    http
      .expectOne('/api/planillas/columnas')
      .flush({ registroUpcm: [], atencionUpcm: [], saludFamiliar: [], gastos: [] });
  }

  function escribir(id: string, valor: string) {
    const campo = raiz().querySelector<HTMLInputElement>(`#${id}`)!;
    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
  }

  function marcar(id: string) {
    raiz().querySelector<HTMLInputElement>(`#${id}`)!.click();
  }

  async function enviar() {
    raiz()
      .querySelector('form')!
      .dispatchEvent(new Event('submit', { cancelable: true }));
    await harness.fixture.whenStable();
  }

  beforeEach(() => sessionStorage.clear());

  it.each([
    ['30.111.222', 'dni', '30.111.222'],
    [' Prueba ', 'nombre', 'Prueba'],
  ])('busca "%s" por %s', async (texto, campo, valor) => {
    await abrir('/pacientes');
    expect(url()).toBe('/pacientes/upcm');
    http.expectOne('/api/pacientes?programa=UPCM').flush([]);
    escribir('texto', texto);
    await enviar();
    const pedido = http.expectOne((r) => r.url === '/api/pacientes');
    expect(pedido.request.params.keys()).toEqual([campo, 'programa']);
    expect(pedido.request.params.get(campo)).toBe(valor);
    expect(url()).toBe('/pacientes/upcm');
    pedido.flush([PACIENTE]);
    await harness.fixture.whenStable();
    expect(raiz().querySelector('tbody')!.textContent).toContain('Prueba, Ana');
    expect(raiz().querySelector('tbody')!.textContent).toContain('Sin validar');
  });

  it('conserva la búsqueda de cada programa al volver del detalle', async () => {
    await abrir('/pacientes/upcm');
    http.expectOne('/api/pacientes?programa=UPCM').flush([]);
    escribir('texto', 'Prueba');
    await enviar();
    http.expectOne('/api/pacientes?nombre=Prueba&programa=UPCM').flush([PACIENTE]);
    await harness.fixture.whenStable();
    raiz().querySelector<HTMLAnchorElement>('tbody a')!.click();
    await vi.waitFor(() => expect(url()).toBe('/pacientes/upcm/7'), { timeout: 5000 });
    abrirFicha();
    await harness.navigateByUrl('/pacientes/salud-familiar');
    http.expectOne('/api/pacientes?programa=SALUD_FAMILIAR');
    expect(raiz().querySelector('h1')!.textContent).toBe('Pacientes de Salud Familiar');
    expect(raiz().querySelector<HTMLInputElement>('#texto')!.value).toBe('');
    await harness.navigateByUrl('/pacientes/upcm');
    http.expectOne('/api/pacientes?nombre=Prueba&programa=UPCM');
    expect(raiz().querySelector<HTMLInputElement>('#texto')!.value).toBe('Prueba');
  });

  it('el detalle de un paciente ajeno avisa que no está en su sede', async () => {
    await abrir('/pacientes/99');
    http.expectOne('/api/planillas/columnas');
    http.expectOne('/api/pacientes/99/ficha').flush(null, { status: 404, statusText: 'Not Found' });
    await harness.fixture.whenStable();
    expect(raiz().querySelector('[role=alert]')!.textContent).toContain('en tu sede');
  });

  it('el alta envía los datos y muestra el paciente', async () => {
    await abrir('/pacientes/upcm/nuevo');
    expect(raiz().querySelector('h1')!.textContent).toBe('Nuevo paciente de UPCM');
    escribir('nombre', ' Ana ');
    escribir('dni', '30.111.222');
    await enviar();
    const pedido = http.expectOne('/api/pacientes');
    expect(pedido.request.body).toEqual({
      nombre: 'Ana',
      apellido: null,
      dni: '30.111.222',
      dniValidado: false,
      fechaNacimiento: null,
      sexo: null,
      telefono: null,
      email: null,
      observacionesIdentidad: null,
      programas: ['UPCM'],
      sede: 'CORRIENTES',
      vincularExistente: false,
      fechaIngreso: hoy(),
    });
    pedido.flush(PACIENTE);
    await vi.waitFor(() => expect(url()).toBe('/pacientes/upcm/7'), { timeout: 5000 });
    abrirFicha();
    await harness.fixture.whenStable();
    expect(raiz().textContent).toContain('se registró correctamente');
    expect(raiz().textContent).toContain('01/03/1980');
  });

  it('no envía un alta incompleta', async () => {
    await abrir('/pacientes/salud-familiar/nuevo', ['CORRIENTES', 'CHACO']);
    escribir('dni', '12345');
    raiz().querySelector<HTMLInputElement>('#dniValidado')!.click();
    await enviar();
    http.expectNone('/api/pacientes');
    const invalidos = [...raiz().querySelectorAll('.is-invalid')].map((e) => e.id);
    expect(invalidos).toEqual(['nombre', 'dni', 'sede']);
  });

  it('un DNI repetido muestra el aviso y conserva lo cargado', async () => {
    await abrir('/pacientes/upcm/nuevo');
    escribir('nombre', 'Ana');
    await enviar();
    http
      .expectOne('/api/pacientes')
      .flush({ mensaje: 'Ya existe' }, { status: 409, statusText: 'Conflict' });
    await harness.fixture.whenStable();
    expect(raiz().querySelector('[role=alert]')!.textContent).toContain('Ya existe');
    expect(raiz().querySelector<HTMLInputElement>('#nombre')!.value).toBe('Ana');
  });

  it('si el DNI ya está en otra sede, pregunta antes de agregarlo', async () => {
    await abrir('/pacientes/upcm/nuevo', ['CHACO']);
    escribir('nombre', 'Ana');
    escribir('dni', '30111222');
    marcar('dniValidado');
    const responder = async () => {
      const pedido = http.expectOne('/api/pacientes');
      pedido.flush(
        { mensaje: 'Ya hay una persona registrada.', codigo: 'DNI_YA_REGISTRADO' },
        { status: 409, statusText: 'Conflict' },
      );
      await harness.fixture.whenStable();
      return pedido.request.body;
    };
    const confirmar = () => raiz().querySelector<HTMLButtonElement>('.alert-warning button');

    await enviar();
    expect((await responder()).vincularExistente).toBe(false);
    expect(raiz().querySelector('.alert-warning')!.textContent).toContain('Ya hay una persona');

    // Si cambia el DNI, la pregunta ya no vale.
    escribir('dni', '30111223');
    await harness.fixture.whenStable();
    expect(confirmar()).toBeNull();

    await enviar();
    await responder();
    confirmar()!.click();
    const pedido = http.expectOne('/api/pacientes');
    expect(pedido.request.body).toMatchObject({
      dni: '30111223',
      sede: 'CHACO',
      vincularExistente: true,
    });
    pedido.flush(PACIENTE);
    await vi.waitFor(() => expect(url()).toBe('/pacientes/upcm/7'), { timeout: 5000 });
    abrirFicha();
    await harness.fixture.whenStable();
    expect(raiz().querySelector('[role=status]')!.textContent).toContain('Se agregó al paciente');
  });

  it.each<[Rol[], boolean]>([
    [['CORRIENTES'], false],
    [['CORRIENTES', 'CHACO'], true],
    [['ADMINISTRADOR'], true],
  ])('con los roles %s, elige y ve la sede: %s', async (roles, ve) => {
    await abrir('/pacientes/upcm/nuevo', roles);
    expect(raiz().querySelector('#sede') !== null).toBe(ve);
    await harness.navigateByUrl('/pacientes/upcm');
    http.expectOne('/api/pacientes?programa=UPCM').flush([PACIENTE]);
    await harness.fixture.whenStable();
    expect(raiz().querySelector('tbody')!.textContent!.includes('Corrientes')).toBe(ve);
  });

  it('la ficha muestra solo el programa del submódulo, con un enlace al otro', async () => {
    const programa = (codigo: 'UPCM' | 'SALUD_FAMILIAR') => ({
      vinculoId: codigo === 'UPCM' ? 3 : 4,
      codigo,
      nombre: codigo,
      sede: 'CORRIENTES',
      estado: 'ACTIVO',
      fechaIngreso: null,
      valores: {},
      imc: null,
      vecesAtendido: 0,
      atencionesCargadas: 0,
      turnosCancelados: 0,
      atenciones: [],
      gastos: [],
      totalGastos: 0,
      derivaciones: [],
      metas: [],
      baja: null,
    });
    const responder = () => {
      http
        .expectOne('/api/pacientes/7/ficha')
        .flush({ ...PACIENTE, programas: [programa('UPCM'), programa('SALUD_FAMILIAR')] });
      http
        .expectOne('/api/planillas/columnas')
        .flush({ registroUpcm: [], atencionUpcm: [], saludFamiliar: [], gastos: [] });
    };
    // Desde la auditoría no se sabe el programa: se pregunta cuál ver.
    await abrir('/pacientes/7');
    responder();
    await harness.fixture.whenStable();
    expect(raiz().querySelectorAll('app-ficha-programa')).toHaveLength(0);
    expect(raiz().textContent).toContain('Está en los dos programas');

    await harness.navigateByUrl('/pacientes/salud-familiar/7');
    responder();
    await harness.fixture.whenStable();
    expect(raiz().querySelectorAll('app-ficha-programa')).toHaveLength(1);
    expect(raiz().querySelector('app-ficha-programa')!.textContent).toContain('Gastos');
    const enlace = [...raiz().querySelectorAll('a')].find((a) =>
      a.textContent!.includes('ver su ficha de UPCM'),
    )!;
    expect(enlace.getAttribute('href')).toBe('/pacientes/upcm/7');
  });

  it('muestra las fechas sin correrlas por la zona horaria', () => {
    const pipe = new FechaPipe();
    expect(pipe.transform('2026-12-15T00:00:00-03:00')).toBe('15/12/2026');
    expect(pipe.transform('2026-12-15T00:00:00Z')).toBe('15/12/2026');
    expect(pipe.transform(null)).toBe('—');
  });
});
