import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from '../../app.routes';
import { authInterceptor } from '../../core/auth/auth.interceptor';
import { Rol } from '../../core/auth/auth.models';
import { EstadoFila, Fila, Importacion, mostrarValor } from './planillas.models';

function fila(filaId: number, estado: EstadoFila, cambios: Partial<Fila> = {}): Fila {
  return {
    filaId,
    hoja: 'JUNIO',
    numero: filaId + 1,
    estado,
    accion: estado === 'ACEPTADA' ? 'ALTA' : null,
    valores: { nombre: 'Ana', apellido: `Prueba ${filaId}`, dni: '30111222', fecha: '2026-06-03' },
    corregidas: [],
    mensajes:
      estado === 'OBSERVADA'
        ? [{ columna: 'dni', texto: 'DNI: tiene que tener 7 u 8 números.', error: true }]
        : [],
    pacienteId: null,
    ...cambios,
  };
}

function importacion(filas: Fila[], estado: 'PENDIENTE' | 'CONFIRMADA' = 'PENDIENTE'): Importacion {
  return {
    resumen: {
      importacionId: 5,
      nombreArchivo: 'planilla.xlsx',
      sede: 'CORRIENTES',
      fecha: '2026-12-16T12:00:00Z',
      estado,
      totalFilas: filas.length,
      filasAceptadas: filas.filter((f) => f.estado === 'ACEPTADA').length,
      filasObservadas: filas.filter((f) => f.estado === 'OBSERVADA').length,
    },
    hojas: [
      {
        nombre: 'JUNIO',
        filas: filas.length,
        columnas: [
          { clave: 'dni', titulo: 'DNI', opciones: [] },
          { clave: 'nombre', titulo: 'Nombre', opciones: [] },
          { clave: 'fecha', titulo: 'Fecha', opciones: [] },
        ],
        columnasIgnoradas: [],
      },
    ],
    hojasIgnoradas: [{ nombre: 'ABRIL', motivo: 'No tiene las columnas esperadas.' }],
    filas,
  };
}

describe('Importar y exportar', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  const raiz = () => harness.fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ');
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

  async function abrirRevision(filas: Fila[]) {
    await abrir('/planillas/5');
    http.expectOne('/api/importaciones/5').flush(importacion(filas));
    await harness.fixture.whenStable();
  }

  async function tocar(boton: string) {
    const elemento = [...raiz().querySelectorAll('button')].find(
      (b) => b.textContent!.trim() === boton || b.getAttribute('aria-label') === boton,
    );
    if (!elemento) throw new Error(`No está el botón "${boton}"`);
    elemento.click();
    await harness.fixture.whenStable();
  }

  function elegirArchivo(nombre: string) {
    const campo = raiz().querySelector<HTMLInputElement>('#archivo')!;
    Object.defineProperty(campo, 'files', {
      value: [new File(['x'], nombre)],
      configurable: true,
    });
    campo.dispatchEvent(new Event('change'));
  }

  beforeEach(() => sessionStorage.clear());

  it('muestra las fechas como dd/mm/aaaa y deja igual lo demás', () => {
    expect(mostrarValor('2026-06-03')).toBe('03/06/2026');
    expect(mostrarValor('1.62')).toBe('1.62');
    expect(mostrarValor(undefined)).toBe('');
  });

  it('con una sola sede, sube el archivo sin preguntarla y abre la revisión', async () => {
    await abrir('/planillas');
    expect(raiz().querySelector('#sede')).toBeNull();
    elegirArchivo('planilla.xlsx');
    await tocar('Subir y revisar');
    const pedido = http.expectOne({ method: 'POST', url: '/api/importaciones' });
    expect((pedido.request.body as FormData).get('sede')).toBe('CORRIENTES');
    pedido.flush(importacion([fila(1, 'ACEPTADA')]));
    await vi.waitFor(() => expect(url()).toBe('/planillas/5'));
  });

  it('el administrador general tiene que elegir la sede', async () => {
    await abrir('/planillas', ['ADMINISTRADOR']);
    elegirArchivo('planilla.xlsx');
    await tocar('Subir y revisar');
    http.expectNone({ method: 'POST', url: '/api/importaciones' });
    expect(raiz().querySelector('#sede')!.classList).toContain('is-invalid');
    expect(texto()).toContain('Exportar Corrientes');
    expect(texto()).toContain('Exportar Chaco');
  });

  it('no sube un archivo que no es .xlsx', async () => {
    await abrir('/planillas');
    elegirArchivo('planilla.csv');
    await tocar('Subir y revisar');
    http.expectNone({ method: 'POST', url: '/api/importaciones' });
    expect(texto()).toContain('Tiene que ser un Excel (.xlsx)');
  });

  it('empieza por las filas con problemas e informa las hojas que no usa', async () => {
    await abrirRevision([fila(1, 'ACEPTADA'), fila(2, 'OBSERVADA')]);
    expect(texto()).toContain('Prueba 2, Ana');
    expect(texto()).not.toContain('Prueba 1, Ana');
    expect(texto()).toContain('DNI: tiene que tener 7 u 8 números.');
    expect(texto()).toContain('ABRIL');
    await tocar('Todas (2)');
    expect(texto()).toContain('Prueba 1, Ana');
  });

  it('al corregir manda solo lo que cambió', async () => {
    await abrirRevision([fila(1, 'ACEPTADA'), fila(2, 'OBSERVADA')]);
    await tocar('Corregir JUNIO, fila 3');
    const dni = raiz().querySelector<HTMLInputElement>('#col-dni')!;
    expect(dni.classList).toContain('is-invalid');
    expect(raiz().querySelector<HTMLInputElement>('#col-fecha')!.value).toBe('03/06/2026');

    await tocar('Guardar corrección');
    expect(texto()).toContain('No cambiaste ningún dato.');

    dni.value = '30111333';
    dni.dispatchEvent(new Event('input'));
    await tocar('Guardar corrección');
    const pedido = http.expectOne('/api/importaciones/5/filas/2');
    expect(pedido.request.body).toEqual({ valores: { dni: '30111333' }, excluida: false });
    pedido.flush(importacion([fila(1, 'ACEPTADA'), fila(2, 'ACEPTADA')]));
    await harness.fixture.whenStable();
    expect(texto()).toContain('JUNIO, fila 3: lista para cargar.');
    expect(raiz().querySelector('#col-dni')).toBeNull();
  });

  it('si la fila sigue con problemas, queda abierta', async () => {
    await abrirRevision([fila(2, 'OBSERVADA')]);
    await tocar('Corregir JUNIO, fila 3');
    const dni = raiz().querySelector<HTMLInputElement>('#col-dni')!;
    dni.value = '12';
    dni.dispatchEvent(new Event('input'));
    await tocar('Guardar corrección');
    http
      .expectOne('/api/importaciones/5/filas/2')
      .flush(importacion([fila(2, 'OBSERVADA', { valores: { dni: '12' }, corregidas: ['dni'] })]));
    await harness.fixture.whenStable();
    expect(texto()).toContain('La fila todavía tiene problemas.');
    expect(raiz().querySelector<HTMLInputElement>('#col-dni')!.value).toBe('12');
  });

  it('excluye una fila y la vuelve a incluir', async () => {
    await abrirRevision([fila(2, 'OBSERVADA')]);
    await tocar('Excluir JUNIO, fila 3');
    const pedido = http.expectOne('/api/importaciones/5/filas/2');
    expect(pedido.request.body).toEqual({ valores: {}, excluida: true });
    pedido.flush(importacion([fila(2, 'RECHAZADA')]));
    await harness.fixture.whenStable();
    expect(texto()).toContain('no se va a cargar');
    await tocar('Incluir JUNIO, fila 3');
    expect(http.expectOne('/api/importaciones/5/filas/2').request.body.excluida).toBe(false);
  });

  it('pide confirmación antes de cargar y después no deja corregir', async () => {
    await abrirRevision([fila(1, 'ACEPTADA'), fila(2, 'OBSERVADA')]);
    await tocar('Cargar las filas listas');
    http.expectNone('/api/importaciones/5/confirmar');
    expect(texto()).toContain('Las filas con problemas no se cargan');
    await tocar('Sí, cargar');
    http
      .expectOne('/api/importaciones/5/confirmar')
      .flush(
        importacion([fila(1, 'ACEPTADA', { pacienteId: 7 }), fila(2, 'OBSERVADA')], 'CONFIRMADA'),
      );
    await harness.fixture.whenStable();
    expect(texto()).toContain('Se cargó 1 fila.');
    expect(raiz().querySelector('a[href="/pacientes/7"]')).not.toBeNull();
    expect(texto()).toContain('No se cargó');
    expect(texto()).not.toContain('Excluir');
  });

  it('si la carga falla, muestra el mensaje y se puede volver a intentar', async () => {
    await abrirRevision([fila(1, 'ACEPTADA')]);
    await tocar('Cargar las filas listas');
    await tocar('Sí, cargar');
    http
      .expectOne('/api/importaciones/5/confirmar')
      .flush(
        { mensaje: 'Otra persona registró a uno de los pacientes al mismo tiempo.' },
        { status: 409, statusText: 'Conflict' },
      );
    await harness.fixture.whenStable();
    expect(raiz().querySelector('[role=alert]')!.textContent).toContain('Otra persona registró');
    await tocar('Sí, cargar');
    http.expectOne('/api/importaciones/5/confirmar');
  });

  it('cancelar vuelve a la lista con un aviso', async () => {
    await abrirRevision([fila(1, 'ACEPTADA')]);
    await tocar('Cancelar importación');
    await tocar('Sí, cancelar la importación');
    http.expectOne('/api/importaciones/5/cancelar').flush(null);
    await vi.waitFor(() => expect(url()).toBe('/planillas'));
    await harness.fixture.whenStable();
    expect(texto()).toContain('Se canceló la importación');
  });
});
