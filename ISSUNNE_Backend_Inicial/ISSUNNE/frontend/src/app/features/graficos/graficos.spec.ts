import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Rol } from '../../core/auth/auth.models';
import { hoy } from '../../shared/fechas';
import { CodigoPrograma } from '../pacientes/pacientes.models';
import { marcas } from './grafico';
import { Graficos } from './graficos';
import { Indicadores, mesesEntre, mesHace, nombreDeMes } from './graficos.models';

const ACTUAL = hoy().slice(0, 7);
const VIEJO = mesHace(ACTUAL, 5);

const gasto = (otros: Partial<Indicadores['gastos'][number]>) => ({
  sede: 'CORRIENTES' as const,
  programa: 'SALUD_FAMILIAR' as CodigoPrograma,
  mes: ACTUAL as string | null,
  mesDelRegistro: false,
  clase: 'ESTUDIO' as 'ESTUDIO' | 'ATENCION',
  estudio: 'Laboratorio',
  importe: 1000,
  cantidad: 1,
  sinImporte: 0,
  ...otros,
});

const INDICADORES: Indicadores = {
  gastos: [
    gasto({ mes: VIEJO, importe: 20000, cantidad: 3, mesDelRegistro: true }),
    gasto({ sede: 'CHACO' }),
    gasto({ estudio: 'Mamografía', importe: 30000 }),
    gasto({ estudio: 'Radiografías', importe: 0, sinImporte: 1 }),
    gasto({ mes: null, importe: 500 }),
    gasto({ clase: 'ATENCION', estudio: 'Nutrición', importe: 700 }),
    gasto({ programa: 'UPCM', clase: 'ATENCION', estudio: 'Cardiología', importe: 4000 }),
    gasto({ programa: 'UPCM', estudio: 'Fondo de ojo', importe: 2000, mes: VIEJO }),
  ],
  atenciones: [
    { sede: 'CORRIENTES', programa: 'UPCM', mes: VIEJO, atendidas: 6, canceladas: 1 },
    { sede: 'CORRIENTES', programa: 'UPCM', mes: ACTUAL, atendidas: 2, canceladas: 1 },
    { sede: 'CORRIENTES', programa: 'SALUD_FAMILIAR', mes: ACTUAL, atendidas: 3, canceladas: 1 },
  ],
  cancelaciones: [
    {
      sede: 'CORRIENTES',
      programa: 'UPCM',
      mes: VIEJO,
      tipo: 'Salud',
      cantidad: 1,
      textos: ['Enfermo'],
    },
    {
      sede: 'CORRIENTES',
      programa: 'UPCM',
      mes: ACTUAL,
      tipo: 'Salud',
      cantidad: 1,
      textos: ['Con fiebre'],
    },
    {
      sede: 'CORRIENTES',
      programa: 'SALUD_FAMILIAR',
      mes: ACTUAL,
      tipo: 'Clima',
      cantidad: 1,
      textos: ['Llovió'],
    },
  ],
  movimientos: [
    { sede: 'CORRIENTES', programa: 'UPCM', mes: VIEJO, ingresos: 3, bajas: 0 },
    { sede: 'CORRIENTES', programa: 'UPCM', mes: ACTUAL, ingresos: 1, bajas: 2 },
    { sede: 'CHACO', programa: 'SALUD_FAMILIAR', mes: ACTUAL, ingresos: 2, bajas: 1 },
    { sede: 'CORRIENTES', programa: 'SALUD_FAMILIAR', mes: null, ingresos: 5, bajas: 0 },
  ],
  derivaciones: [
    {
      sede: 'CORRIENTES',
      programa: 'UPCM',
      mes: VIEJO,
      profesion: 'Nutrición',
      asistieron: 2,
      faltaron: 1,
      sinDato: 0,
    },
    {
      sede: 'CORRIENTES',
      programa: 'UPCM',
      mes: ACTUAL,
      profesion: 'Psicología',
      asistieron: 1,
      faltaron: 0,
      sinDato: 3,
    },
    {
      sede: 'CHACO',
      programa: 'SALUD_FAMILIAR',
      mes: ACTUAL,
      profesion: 'Nutrición',
      asistieron: 0,
      faltaron: 1,
      sinDato: 0,
    },
  ],
  metas: (['CORRIENTES', 'CHACO'] as const).map((sede) => ({
    sede,
    codigo: 'LDL',
    nombre: 'LDL',
    objetivo: `menor a ${sede === 'CHACO' ? 80 : 70} mg/dL`,
    cumplen: sede === 'CHACO' ? 0 : 1,
    noCumplen: sede === 'CHACO' ? 0 : 2,
    sinMedicion: 4,
  })),
};

const VACIO: Indicadores = {
  gastos: [],
  atenciones: [],
  cancelaciones: [],
  metas: [],
  movimientos: [],
  derivaciones: [],
};

describe('Gráficos', () => {
  let fixture: ComponentFixture<Graficos>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ');
  const graficos = () =>
    [...raiz().querySelectorAll('app-grafico')].map((g) =>
      [...g.querySelectorAll('[role=listitem]')].map((f) => f.getAttribute('aria-label')),
    );

  async function abrir(
    programa: CodigoPrograma,
    datos: Indicadores = INDICADORES,
    rol: Rol = 'ADMINISTRADOR',
  ) {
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
    fixture = TestBed.createComponent(Graficos);
    fixture.componentRef.setInput('programa', programa);
    await fixture.whenStable();
    TestBed.inject(HttpTestingController).expectOne('/api/indicadores').flush(datos);
    await fixture.whenStable();
  }

  async function elegir(id: string, valor: string) {
    const lista = raiz().querySelector<HTMLSelectElement>(`#${id}`)!;
    lista.value = valor;
    lista.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  beforeEach(() => sessionStorage.clear());

  it('Salud Familiar muestra sus atenciones y los gastos, y aclara cuáles no tienen fecha o importe', async () => {
    await abrir('SALUD_FAMILIAR');
    expect(raiz().querySelector('h1')!.textContent).toBe('Gráficos de Salud Familiar');
    expect(texto()).toContain('$ 52.200 en 7 estudios y 1 atención');
    expect(texto()).toContain('Estudios: $ 51.500 · Atenciones con profesionales: $ 700');
    expect(texto()).toContain('$ 20.000 corresponden a gastos sin fecha');
    expect(texto()).toContain('$ 500 no tienen fecha y no están en este gráfico');
    expect(texto()).toContain('Hay 1 estudio sin importe');
    expect(texto()).toContain('3 atenciones');
    expect(texto()).toContain('1 turno cancelado (25 % del total)');
    expect(texto()).toContain('Llovió');
    // Lo de UPCM no aparece.
    expect(texto()).not.toContain('Con fiebre');
    expect(texto()).not.toContain('Cardiología');
    expect(texto()).not.toContain('Metas de UPCM');
    expect(texto()).not.toContain('Psicología');
  });

  it('UPCM muestra los turnos, las metas y sus propios gastos', async () => {
    await abrir('UPCM');
    expect(raiz().querySelector('h1')!.textContent).toBe('Gráficos de UPCM');
    expect(texto()).toContain('8 atenciones');
    expect(texto()).toContain('2 turnos cancelados (20 % del total)');
    expect(texto()).toContain('Metas de UPCM');
    expect(texto()).toContain('$ 6.000 en 1 estudio y 1 atención');
    expect(texto()).not.toContain('Mamografía');
    expect(texto()).not.toContain('Llovió');
    const [, , porMes, porEstudio, porAtencion] = graficos();
    expect(porMes[0]).toContain('Corrientes $ 2.000');
    expect(porEstudio).toEqual(['Fondo de ojo: Corrientes $ 2.000, Chaco $ 0']);
    expect(porAtencion).toEqual(['Cardiología: Corrientes $ 4.000, Chaco $ 0']);
  });

  it('completa los meses vacíos y ordena los estudios por importe', async () => {
    await abrir('SALUD_FAMILIAR');
    const [, , porMes, porEstudio, porAtencion] = graficos();
    expect(porMes).toHaveLength(6);
    expect(porMes[0]).toContain('Corrientes $ 20.000, Chaco $ 0');
    expect(porMes[1]).toContain('Corrientes $ 0, Chaco $ 0');
    expect(porMes[5]).toContain('Corrientes $ 30.700, Chaco $ 1.000');
    expect(porEstudio).toEqual([
      'Mamografía: Corrientes $ 30.000, Chaco $ 0',
      'Laboratorio: Corrientes $ 20.500, Chaco $ 1.000',
    ]);
    expect(porAtencion).toEqual(['Nutrición: Corrientes $ 700, Chaco $ 0']);
  });

  it('ordena los turnos, los motivos y las metas de cada sede', async () => {
    await abrir('UPCM');
    const todos = graficos();
    const [turnos, motivos] = todos;
    const [corrientes, chaco] = todos.slice(-2);
    expect(turnos[0]).toContain('Atenciones 6, Turnos cancelados 1');
    expect(motivos).toEqual(['Salud: Turnos cancelados 2']);
    expect(texto()).toContain('Con fiebre');
    expect(corrientes).toEqual(['LDL (menor a 70 mg/dL): Cumplen 1, No cumplen 2, Sin medición 4']);
    expect(chaco[0]).toContain('LDL (menor a 80 mg/dL): Cumplen 0');
  });

  it('cada programa muestra solo sus ingresos, bajas y derivaciones', async () => {
    await abrir('UPCM');
    let [, , , , , ingresos, bajas, porMes, porProfesion] = graficos();
    expect(texto()).toContain('4 ingresos');
    expect(texto()).toContain('2 bajas');
    expect(ingresos).toHaveLength(6);
    expect(ingresos[0]).toContain('Corrientes 3, Chaco 0');
    expect(ingresos[5]).toContain('Corrientes 1, Chaco 0');
    // Las bajas empiezan en el primer mes que tiene alguna.
    expect(bajas).toEqual([expect.stringContaining('Corrientes 2, Chaco 0')]);
    expect(texto()).toContain('7 turnos');
    expect(texto()).toContain('75 % de asistencia (3 de 4 con dato)');
    expect(porMes[5]).toContain('Asistieron 1, Faltaron 0, Sin dato 3');
    expect(porProfesion).toEqual([
      'Psicología: Asistieron 1, Faltaron 0, Sin dato 3',
      'Nutrición: Asistieron 2, Faltaron 1, Sin dato 0',
    ]);

    TestBed.resetTestingModule();
    await abrir('SALUD_FAMILIAR');
    [, , , , , ingresos, bajas, porMes, porProfesion] = graficos();
    expect(texto()).toContain('7 ingresos');
    expect(texto()).toContain('1 baja');
    expect(texto()).toContain('Los que no tienen fecha de ingreso (5)');
    expect(texto()).toContain('1 turno');
    expect(texto()).toContain('0 % de asistencia (0 de 1 con dato)');
    expect(porProfesion).toEqual(['Nutrición: Asistieron 0, Faltaron 1, Sin dato 0']);
  });

  it('las metas muestran el porcentaje de los medidos y no dependen del período', async () => {
    await abrir('UPCM');
    const metas = () => raiz().querySelector('section:last-of-type')!.textContent!;
    expect(metas()).toContain('1 de 3 (33 %)');
    expect(metas()).toContain('Sin medir');
    const antes = metas();
    await elegir('periodo', '3');
    expect(metas()).toBe(antes);
    await elegir('sede', 'CHACO');
    expect(metas()).not.toContain('1 de 3');
  });

  it('los filtros cambian todos los números', async () => {
    await abrir('SALUD_FAMILIAR');
    await elegir('periodo', '3');
    expect(texto()).toContain('$ 31.700 en 3 estudios y 1 atención');
    await elegir('sede', 'CHACO');
    expect(texto()).toContain('$ 1.000 en 1 estudio');
    expect(graficos()[0][0]).toMatch(/: Chaco \$ 1.000$/);

    TestBed.resetTestingModule();
    await abrir('UPCM');
    await elegir('periodo', '3');
    expect(texto()).toContain('2 atenciones');
    expect(texto()).not.toContain('Enfermo');
    expect(texto()).toContain('1 ingreso');
    await elegir('sede', 'CHACO');
    expect(texto()).toContain('No hay atenciones de UPCM en este período');
  });

  it('con "Un mes" muestra solo el mes elegido', async () => {
    await abrir('UPCM');
    expect(raiz().querySelector('#mes')).toBeNull();
    await elegir('periodo', 'mes');
    const opciones = [...raiz().querySelectorAll<HTMLOptionElement>('#mes option')];
    // Del mes actual hacia atrás, hasta el primero con datos.
    expect(opciones.map((o) => o.value)).toEqual([0, 1, 2, 3, 4, 5].map((n) => mesHace(ACTUAL, n)));
    expect(opciones[0].selected).toBe(true);
    expect(texto()).toContain('2 atenciones');
    expect(texto()).toContain('1 ingreso');
    expect(texto()).toContain('4 turnos');
    expect(texto()).not.toContain('Enfermo');

    await elegir('mes', VIEJO);
    expect(texto()).toContain('6 atenciones');
    expect(texto()).toContain('Enfermo');
    expect(texto()).not.toContain('Con fiebre');
    expect(texto()).toContain('No hay bajas con fecha en este período');
    expect(graficos()[0]).toHaveLength(1);

    await elegir('mes', mesHace(ACTUAL, 2));
    expect(texto()).toContain('No hay atenciones de UPCM en este período');
    // Las metas no dependen del mes.
    expect(texto()).toContain('1 de 3 (33 %)');
  });

  it('el color de cada sede no cambia al filtrar', async () => {
    const color = () => raiz().querySelector<HTMLElement>('.fila .parte')!.style.background;
    await abrir('SALUD_FAMILIAR');
    const corrientes = color();
    await elegir('sede', 'CHACO');
    expect(color()).not.toBe(corrientes);
  });

  it('muestra el detalle al enfocar una columna', async () => {
    await abrir('SALUD_FAMILIAR');
    const gastos = raiz().querySelector('[aria-labelledby=titulo-gastos]')!;
    const ultima = [...gastos.querySelectorAll('.banda')][5];
    ultima.dispatchEvent(new Event('focus'));
    await fixture.whenStable();
    expect(raiz().querySelector('.detalle')!.textContent!.replace(/\s+/g, ' ')).toContain(
      '$ 30.700 Corrientes $ 1.000 Chaco $ 31.700 en total',
    );
    ultima.dispatchEvent(new Event('blur'));
    await fixture.whenStable();
    expect(raiz().querySelector('.detalle')).toBeNull();
  });

  it('el administrador de una sede no elige sede, y sin datos se explica cómo cargarlos', async () => {
    await abrir('SALUD_FAMILIAR', VACIO, 'CORRIENTES');
    expect(raiz().querySelector('#sede')).toBeNull();
    expect(raiz().querySelector('app-grafico')).toBeNull();
    expect(texto()).toContain('importar desde una planilla');
  });

  describe('el PDF', () => {
    let nombres: string[];
    const boton = () =>
      [...raiz().querySelectorAll<HTMLButtonElement>('button')].find((b) =>
        b.textContent!.includes('PDF'),
      )!;
    const pedido = () =>
      TestBed.inject(HttpTestingController).expectOne((p) => p.url === '/api/reportes/indicadores');
    const parametros = (p: ReturnType<typeof pedido>) =>
      Object.fromEntries(p.request.params.keys().map((k) => [k, p.request.params.get(k)]));

    beforeEach(() => {
      nombres = [];
      URL.createObjectURL = vi.fn(() => 'blob:prueba');
      URL.revokeObjectURL = vi.fn();
      vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
        this: HTMLAnchorElement,
      ) {
        nombres.push(this.download);
      });
    });
    afterEach(() => vi.restoreAllMocks());

    it('con "Todo" va del primer mes con datos al actual, con las dos sedes', async () => {
      await abrir('UPCM');
      expect(texto()).toContain(
        `El PDF tiene estos indicadores en tablas, de ${nombreDeMes(VIEJO, 'long').toLowerCase()} de ${VIEJO.slice(0, 4)} a `,
      );
      expect(texto()).toContain('una sección por sede, sin datos de pacientes.');
      boton().click();
      await fixture.whenStable();
      expect(boton().disabled).toBe(true);
      expect(boton().textContent).toContain('Preparando el PDF');
      const p = pedido();
      expect(p.request.responseType).toBe('blob');
      expect(parametros(p)).toEqual({ programa: 'UPCM', desde: VIEJO, hasta: ACTUAL });
      p.flush(new Blob(['%PDF-'], { type: 'application/pdf' }));
      await fixture.whenStable();
      expect(nombres).toEqual([
        `ISSUNNE indicadores UPCM Corrientes y Chaco ${VIEJO} a ${ACTUAL}.pdf`,
      ]);
      expect(boton().disabled).toBe(false);
    });

    it('usa la sede y el mes elegidos', async () => {
      await abrir('SALUD_FAMILIAR');
      await elegir('periodo', 'mes');
      await elegir('mes', VIEJO);
      await elegir('sede', 'CHACO');
      expect(texto()).toContain(', de Chaco, sin datos de pacientes.');
      boton().click();
      const p = pedido();
      expect(parametros(p)).toEqual({
        programa: 'SALUD_FAMILIAR',
        desde: VIEJO,
        hasta: VIEJO,
        sede: 'CHACO',
      });
      p.flush(new Blob(['%PDF-']));
      await fixture.whenStable();
      expect(nombres[0]).toBe(`ISSUNNE indicadores Salud Familiar Chaco ${VIEJO} a ${VIEJO}.pdf`);
    });

    it('con "Este año" va de enero al mes actual', async () => {
      await abrir('UPCM', INDICADORES, 'CORRIENTES');
      await elegir('periodo', 'anio');
      expect(texto()).not.toContain('una sección por sede');
      boton().click();
      const p = pedido();
      expect(parametros(p)).toEqual({
        programa: 'UPCM',
        desde: `${ACTUAL.slice(0, 4)}-01`,
        hasta: ACTUAL,
      });
      p.flush(new Blob(['%PDF-']));
    });

    it('con "Todo" abarca hasta 36 meses, los más recientes', async () => {
      const viejisimo = mesHace(ACTUAL, 40);
      await abrir('UPCM', {
        ...INDICADORES,
        movimientos: [
          ...INDICADORES.movimientos,
          { sede: 'CORRIENTES', programa: 'UPCM', mes: viejisimo, ingresos: 1, bajas: 0 },
        ],
      });
      expect(texto()).toContain('Abarca hasta 36 meses: los más recientes.');
      boton().click();
      const p = pedido();
      expect(parametros(p)['desde']).toBe(mesHace(ACTUAL, 35));
      p.flush(new Blob(['%PDF-']));
    });

    it('muestra el mensaje de error de la API', async () => {
      await abrir('UPCM');
      boton().click();
      pedido().flush(
        new Blob([JSON.stringify({ mensaje: 'Revisá los datos del reporte.' })], {
          type: 'application/json',
        }),
        { status: 400, statusText: 'Bad Request' },
      );
      await new Promise((listo) => setTimeout(listo));
      await fixture.whenStable();
      expect(raiz().querySelector('[role=alert]')!.textContent).toContain(
        'Revisá los datos del reporte.',
      );
      expect(nombres).toEqual([]);
      expect(boton().disabled).toBe(false);
    });
  });

  it.each([
    [0, [0, 1]],
    [1, [0, 1]],
    [3, [0, 1, 2, 3]],
    [7, [0, 2, 4, 6, 8]],
    [31000, [0, 10000, 20000, 30000, 40000]],
    [100, [0, 20, 40, 60, 80, 100]],
  ])('el eje para %s usa números redondos', (mayor, esperadas) => {
    expect(marcas(mayor)).toEqual(esperadas);
  });

  it('cuenta bien los meses al cambiar de año', () => {
    expect(mesHace('2026-02', 3)).toBe('2025-11');
    expect(mesHace('2026-12', -1)).toBe('2027-01');
    expect(mesesEntre(['2026-01', '2025-11'])).toEqual(['2025-11', '2025-12', '2026-01']);
    expect(nombreDeMes('2026-09', 'short')).toBe('sep');
    expect(nombreDeMes('2026-09', 'long')).toBe('Septiembre');
  });
});
