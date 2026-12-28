import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { hoy } from '../../shared/fechas';
import { DetallePaciente } from './detalle-paciente';
import {
  agrupar,
  ColumnaFicha,
  ColumnasFicha,
  Ficha,
  leerPesos,
  ProgramaFicha,
} from './ficha.models';

function columna(
  clave: string,
  titulo: string,
  grupo: ColumnaFicha['grupo'],
  tipo: ColumnaFicha['tipo'],
  otros: Partial<ColumnaFicha> = {},
): ColumnaFicha {
  return {
    clave,
    titulo,
    grupo,
    tipo,
    opciones: [],
    minimo: null,
    maximo: null,
    futura: false,
    codigo: null,
    ...otros,
  };
}

const COLUMNAS: ColumnasFicha = {
  registroUpcm: [
    columna('motivo', 'Motivo de ingreso', 'REGISTRO', 'TEXTO'),
    columna('peso', 'Peso inicial kg', 'REGISTRO', 'DECIMAL', { minimo: 20, maximo: 400 }),
    columna('hta', 'HTA', 'FACTOR', 'FACTOR', { opciones: ['Sí', 'No', 'Sin dato'] }),
    columna('erc', 'ERC', 'FACTOR', 'FACTOR', { opciones: ['Sí', 'No', 'Sin dato'] }),
  ],
  atencionUpcm: [
    columna('fecha', 'Fecha', 'ASISTENCIA', 'FECHA'),
    columna('numero', 'N° de control', 'ASISTENCIA', 'ENTERO', { minimo: 0 }),
    columna('cancelado', '¿Turno cancelado?', 'ASISTENCIA', 'SINO', { opciones: ['Sí', 'No'] }),
    columna('circuito', '¿Circuito completo?', 'ASISTENCIA', 'RESPUESTA', {
      opciones: ['Sí', 'No'],
    }),
    columna('motivoAusencia', 'Motivo de ausencias', 'ASISTENCIA', 'TEXTO'),
    columna('peso', 'Peso kg', 'MEDICION', 'DECIMAL', { minimo: 20 }),
    columna('pas', 'PAS', 'MEDICION', 'ENTERO', { minimo: 50 }),
    columna('pad', 'PAD', 'MEDICION', 'ENTERO', { minimo: 20 }),
    columna('proximo', 'Próximo control', 'MEDICION', 'FECHA', { futura: true }),
    columna('observaciones', 'Observaciones', 'ASISTENCIA', 'TEXTO'),
  ],
  saludFamiliar: [columna('medico', 'Médico/a referente', 'REGISTRO', 'TEXTO')],
  atencionSaludFamiliar: [
    columna('fecha', 'Fecha', 'ASISTENCIA', 'FECHA'),
    columna('cancelado', '¿Turno cancelado?', 'ASISTENCIA', 'SINO', { opciones: ['Sí', 'No'] }),
    columna('motivoConsulta', 'Motivo de la consulta', 'ASISTENCIA', 'TEXTO'),
    columna('medico', 'Médico/a que atendió', 'ASISTENCIA', 'TEXTO'),
    columna('peso', 'Peso kg', 'MEDICION', 'DECIMAL', { minimo: 2 }),
    columna('pas', 'PAS', 'MEDICION', 'ENTERO', { minimo: 50 }),
    columna('pad', 'PAD', 'MEDICION', 'ENTERO', { minimo: 20 }),
    columna('derivaciones', 'Derivaciones', 'ASISTENCIA', 'TEXTO'),
    columna('debeVolver', '¿Debe volver?', 'ASISTENCIA', 'RESPUESTA', { opciones: ['Sí', 'No'] }),
    columna('motivoAusencia', 'Motivo de la cancelación', 'ASISTENCIA', 'TEXTO'),
    columna('observaciones', 'Observaciones', 'ASISTENCIA', 'TEXTO'),
  ],
  gastos: [
    columna('laboratorio', 'Laboratorio ($)', 'GASTO', 'IMPORTE', { codigo: 'LABORATORIO' }),
    columna('mamografia', 'Mamografía ($)', 'GASTO', 'IMPORTE', { codigo: 'MAMOGRAFIA' }),
  ],
};

const UPCM: ProgramaFicha = {
  vinculoId: 3,
  codigo: 'UPCM',
  nombre: 'UPCM',
  sede: 'CORRIENTES',
  estado: 'ACTIVO',
  fechaIngreso: '2026-06-01T00:00:00',
  valores: { motivo: 'Control', peso: 82.5, hta: 'Sí: con medicación' },
  imc: 30.3,
  vecesAtendido: 3,
  atencionesCargadas: 2,
  turnosCancelados: 1,
  atenciones: [
    {
      id: 'A1',
      orden: 2,
      fecha: '2026-06-10T00:00:00',
      cancelada: false,
      valores: {
        fecha: '2026-06-10',
        numero: 2,
        cancelado: 'No',
        circuito: 'En proceso',
        peso: 80,
      },
      imc: 29.4,
    },
    {
      id: 'A2',
      orden: null,
      fecha: '2026-07-10T00:00:00',
      cancelada: true,
      valores: { fecha: '2026-07-10', numero: 0, cancelado: 'Sí', motivoAusencia: 'Viaje' },
      imc: null,
    },
    {
      id: 'A3',
      orden: 3,
      fecha: '2026-08-10T00:00:00',
      cancelada: false,
      valores: { fecha: '2026-08-10', cancelado: 'No', pas: 130, pad: 85, proximo: '2027-01-05' },
      imc: null,
    },
  ],
  gastos: [],
  totalGastos: 0,
  metas: [
    {
      codigo: 'PRESION',
      nombre: 'Presión arterial',
      objetivo: 'menor a 130/80 mmHg',
      medido: '130/85 mmHg',
      fecha: '2026-08-10T00:00:00',
      alIngreso: false,
      cumple: false,
      propia: false,
    },
    {
      codigo: 'LDL',
      nombre: 'LDL',
      objetivo: 'menor a 70 mg/dL',
      medido: '69,5 mg/dL',
      fecha: '2026-06-01T00:00:00',
      alIngreso: true,
      cumple: true,
      propia: false,
    },
    {
      codigo: 'TG',
      nombre: 'Triglicéridos',
      objetivo: 'menor a 150 mg/dL',
      medido: null,
      fecha: null,
      alIngreso: false,
      cumple: null,
      propia: false,
    },
  ],
  derivaciones: [
    {
      derivacionId: 11,
      profesion: 'Nutrición',
      fechaTurno: '2026-06-20T00:00:00',
      asistio: null,
    },
    {
      derivacionId: 12,
      profesion: 'Oftalmología',
      fechaTurno: '2099-01-15T00:00:00',
      asistio: null,
    },
  ],
  baja: null,
  familiares: null,
  hbA1c: {
    meta: 7,
    metaSede: 7,
    propia: false,
    motivo: null,
    ultima: 7.4,
    fecha: '2026-06-10T00:00:00',
    alIngreso: false,
    enMeta: false,
    cadaMeses: 3,
    proxima: '2026-09-10T00:00:00',
    estado: 'VENCIDA',
  },
  tiposDeGasto: [
    { codigo: 'LABORATORIO', nombre: 'Laboratorio', clase: 'ESTUDIO', activo: true },
    { codigo: 'FONDO_DE_OJO', nombre: 'Fondo de ojo', clase: 'ESTUDIO', activo: true },
    { codigo: 'CARDIOLOGIA', nombre: 'Cardiología', clase: 'ATENCION', activo: true },
  ],
};

const SALUD_FAMILIAR: ProgramaFicha = {
  ...UPCM,
  vinculoId: 4,
  codigo: 'SALUD_FAMILIAR',
  nombre: 'Salud Familiar',
  valores: {},
  imc: null,
  vecesAtendido: 0,
  atencionesCargadas: 0,
  turnosCancelados: 0,
  atenciones: [],
  gastos: [
    {
      gastoId: 8,
      fecha: null,
      categoria: 'LABORATORIO',
      importe: 1500.5,
      observaciones: null,
      nombre: 'Laboratorio',
      clase: 'ESTUDIO',
    },
  ],
  totalGastos: 1500.5,
  metas: [],
  derivaciones: [],
  familiares: { posee: null, lista: [] },
  hbA1c: null,
  tiposDeGasto: [
    { codigo: 'LABORATORIO', nombre: 'Laboratorio', clase: 'ESTUDIO', activo: true },
    { codigo: 'MAMOGRAFIA', nombre: 'Mamografía', clase: 'ESTUDIO', activo: true },
    { codigo: 'NUTRICION', nombre: 'Nutrición', clase: 'ATENCION', activo: true },
  ],
};

const FICHA: Ficha = {
  pacienteId: 7,
  dni: '30111222',
  dniValidado: true,
  nombre: 'Ana',
  apellido: 'Prueba',
  fechaNacimiento: null,
  sexo: 'Femenino',
  telefono: null,
  email: null,
  observacionesIdentidad: 'Revisar el DNI',
  programas: [UPCM, SALUD_FAMILIAR],
};

describe('Ficha del paciente', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<DetallePaciente>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ');
  const campo = (id: string) => raiz().querySelector<HTMLInputElement>(`#${id}`);

  function boton(nombre: string): HTMLButtonElement {
    const encontrado = [...raiz().querySelectorAll('button')].find((b) =>
      (b.getAttribute('aria-label') ?? b.textContent!)
        .replace(/\s+/g, ' ')
        .trim()
        .startsWith(nombre),
    );
    if (!encontrado) throw new Error(`No está el botón ${nombre}`);
    return encontrado;
  }

  async function tocar(nombre: string) {
    boton(nombre).click();
    await fixture.whenStable();
  }

  function escribir(id: string, valor: string) {
    const control = campo(id)!;
    control.value = valor;
    control.dispatchEvent(new Event(control.tagName === 'SELECT' ? 'change' : 'input'));
  }

  async function guardar() {
    raiz()
      .querySelector('form')!
      .dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  }

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(DetallePaciente);
    fixture.componentRef.setInput('id', '7');
    fixture.componentRef.setInput('programa', 'UPCM');
    await fixture.whenStable();
    http.expectOne('/api/pacientes/7/ficha').flush(FICHA);
    http.expectOne('/api/planillas/columnas').flush(COLUMNAS);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  /** Como entrar desde el otro submódulo: no vuelve a pedir la ficha. */
  async function verPrograma(programa: 'UPCM' | 'SALUD_FAMILIAR') {
    fixture.componentRef.setInput('programa', programa);
    await fixture.whenStable();
  }

  it('muestra los datos de ingreso y la lista de atenciones, sin contar los turnos cancelados', () => {
    expect(texto()).toContain('82,5');
    expect(texto()).toContain('Sí: con medicación');
    expect(texto()).not.toContain('ERC');
    expect(texto()).toContain('3 atenciones');
    expect(texto()).toContain('Aparte, 1 turno cancelado');
    expect(texto()).toContain('hay 1 atención más que no está cargada');
    expect(texto()).toContain('2ª atención · 10/06/2026');
    expect(texto()).toContain('Turno cancelado · 10/07/2026 Viaje');
    expect(texto()).toContain(
      '3ª atención · 10/08/2026 Presión 130/85 · Próximo control 05/01/2027',
    );
    expect(texto()).not.toContain('Falta cargar el próximo control');
  });

  it('corrige los datos personales y vuelve a mostrarlos', async () => {
    expect(texto()).toContain('Revisar el DNI');
    await tocar('Modificar los datos personales');
    expect(campo('nombre')!.value).toBe('Ana');
    expect(campo('dniValidado')!.checked).toBe(true);
    await guardar();
    expect(texto()).toContain('No cambiaste ningún dato');
    http.expectNone('/api/pacientes/7');

    escribir('telefono', ' 379 4000000 ');
    escribir('observaciones', '');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({
      nombre: 'Ana',
      apellido: 'Prueba',
      dni: '30111222',
      dniValidado: true,
      fechaNacimiento: null,
      sexo: 'Femenino',
      telefono: '379 4000000',
      email: null,
      observacionesIdentidad: null,
    });
    pedido.flush(null, { status: 204, statusText: 'No Content' });
    http
      .expectOne('/api/pacientes/7/ficha')
      .flush({ ...FICHA, telefono: '379 4000000', observacionesIdentidad: null });
    await fixture.whenStable();
    expect(texto()).toContain('Se guardaron los datos personales');
    expect(texto()).toContain('Teléfono379 4000000');
    expect(texto()).not.toContain('Revisar el DNI');
    expect(campo('nombre')).toBeNull();
  });

  it('un DNI de otra persona avisa sin perder lo escrito, y cancelar descarta los cambios', async () => {
    await tocar('Modificar los datos personales');
    escribir('dni', '123');
    await guardar();
    expect(campo('dni')!.classList).toContain('is-invalid');
    escribir('dni', '20.333.444');
    await guardar();
    http
      .expectOne('/api/pacientes/7')
      .flush(
        { mensaje: 'Ese DNI validado ya lo tiene otra persona registrada.' },
        { status: 409, statusText: 'Conflict' },
      );
    await fixture.whenStable();
    expect(texto()).toContain('ya lo tiene otra persona');
    expect(campo('dni')!.value).toBe('20.333.444');
    await tocar('Cancelar');
    expect(texto()).toContain('DNI 30111222');
  });

  it('los datos sin subtítulo van antes que los factores de riesgo', () => {
    const hta = { ...COLUMNAS.registroUpcm[2] };
    const grupos = agrupar([hta, COLUMNAS.registroUpcm[1]]);
    expect(grupos.map((g) => g.titulo)).toEqual([null, 'Factores de riesgo']);
  });

  it('cada atención muestra solo sus datos al tocarla', async () => {
    expect(raiz().querySelector('#v3-A1')!.textContent!.trim()).toBe('');
    await tocar('2ª atención');
    expect(raiz().querySelector('#v3-A1')!.textContent).toContain('En proceso');
    await tocar('3ª atención');
    expect(raiz().querySelector('#v3-A1')!.textContent!.trim()).toBe('');
    expect(raiz().querySelector('#v3-A3')!.textContent).toContain('05/01/2027');
  });

  it('la evolución compara el ingreso con cada control, sin los turnos cancelados', () => {
    const filas = [...raiz().querySelectorAll('tr')].map((f) =>
      [...f.querySelectorAll('td')].map((c) => c.textContent),
    );
    expect([...raiz().querySelectorAll('thead th')].map((c) => c.textContent)).toEqual([
      'Control',
      'Peso kg',
      'IMC',
      'Presión',
    ]);
    expect(filas.slice(1)).toEqual([
      ['82,5', '30,3', '—'],
      ['80', '29,4', '—'],
      ['—', '—', '130/85'],
    ]);
  });

  it('muestra si cumple cada meta, y cuándo se midió', () => {
    expect(texto()).toContain(
      'Presión arterial: 130/85 mmHg Meta: menor a 130/80 mmHg · Medido el 10/08/2026 ✗ No cumple',
    );
    expect(texto()).toContain(
      'LDL: 69,5 mg/dL Meta: menor a 70 mg/dL · Dato de ingreso 01/06/2026',
    );
    expect(texto()).toContain('Triglicéridos: sin medición Meta: menor a 150 mg/dL');
    expect(raiz().querySelectorAll('.list-group-item .bg-danger')).toHaveLength(1);
  });

  it('al modificar el registro envía solo lo que cambió', async () => {
    await tocar('Modificar los datos de UPCM');
    expect(campo('v3-peso')!.value).toBe('82,5');
    expect(campo('v3-hta')!.value).toBe('Sí');
    await guardar();
    expect(texto()).toContain('No cambiaste ningún dato');
    escribir('v3-peso', '81');
    escribir('v3-motivo', '');
    escribir('v3-erc', 'No');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/registro');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ valores: { motivo: '', peso: '81', erc: 'No' } });
    pedido.flush({ ...UPCM, valores: { peso: 81 } });
    await fixture.whenStable();
    expect(raiz().querySelector('form')).toBeNull();
    expect(texto()).toContain('Se guardaron los datos.');
  });

  it('muestra cada error junto a su dato y conserva lo escrito', async () => {
    await tocar('+ Nueva atención');
    expect(campo('v3-nueva-cancelado')).toBeNull();
    expect(campo('v3-nueva-fecha')!.max).toBe(hoy());
    expect(campo('v3-nueva-proximo')!.hasAttribute('max')).toBe(false);
    escribir('v3-nueva-peso', '800');
    await guardar();
    http.expectOne('/api/pacientes/7/ficha/3/atenciones').flush(
      {
        mensaje: 'Hay datos para corregir.',
        errores: { peso: 'Peso kg: tiene que estar entre 20 y 400.' },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(raiz().querySelector('#v3-nueva-peso-error')!.textContent).toContain('entre 20 y 400');
    expect(campo('v3-nueva-peso')!.classList).toContain('is-invalid');
    expect(campo('v3-nueva-peso')!.value).toBe('800');
  });

  it('una atención nueva queda abierta al guardarla', async () => {
    await tocar('+ Nueva atención');
    escribir('v3-nueva-fecha', '2026-09-01');
    escribir('v3-nueva-circuito', 'Sí');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/atenciones');
    expect(pedido.request.body).toEqual({ valores: { fecha: '2026-09-01', circuito: 'Sí' } });
    const nueva = {
      id: 'A9',
      orden: 4,
      fecha: '2026-09-01T00:00:00',
      cancelada: false,
      valores: { circuito: 'Sí' },
      imc: null,
    };
    pedido.flush({ ...UPCM, vecesAtendido: 4, atenciones: [...UPCM.atenciones, nueva] });
    await fixture.whenStable();
    expect(texto()).toContain('4 atenciones');
    expect(boton('4ª atención').getAttribute('aria-expanded')).toBe('true');
    expect(raiz().querySelector('[role=note]')!.textContent!.replace(/\s+/g, ' ')).toContain(
      'Falta cargar el próximo control en la 4ª atención del 01/09/2026',
    );
  });

  it('un turno cancelado pide solo la fecha, el motivo y las observaciones', async () => {
    await tocar('+ Nueva atención');
    await tocar('+ Turno cancelado');
    const campos = [...raiz().querySelectorAll('form input, form select, form textarea')];
    expect(campos.map((c) => c.id)).toEqual([
      'v3-nueva-fecha',
      'v3-nueva-motivoAusencia',
      'v3-nueva-observaciones',
    ]);
    escribir('v3-nueva-fecha', '2026-09-01');
    escribir('v3-nueva-motivoAusencia', 'Enfermedad');
    await guardar();
    expect(http.expectOne('/api/pacientes/7/ficha/3/atenciones').request.body).toEqual({
      valores: { fecha: '2026-09-01', motivoAusencia: 'Enfermedad', cancelado: 'Sí' },
    });
  });

  it('un turno cancelado se puede pasar a atención', async () => {
    await tocar('Turno cancelado · 10/07/2026');
    await tocar('Modificar Turno cancelado');
    escribir('v3-A2-cancelado', 'No');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/atenciones/A2');
    expect(pedido.request.body).toEqual({ valores: { cancelado: 'No', numero: '' } });
  });

  it('Salud Familiar carga atenciones con su motivo y médico, y turnos cancelados', async () => {
    await verPrograma('SALUD_FAMILIAR');
    expect(texto()).toContain('0 atenciones');
    expect(texto()).not.toContain('Metas');
    await tocar('+ Nueva atención');
    const campos = [...raiz().querySelectorAll('form input, form select, form textarea')];
    expect(campos.map((c) => c.id)).toContain('v4-nueva-motivoConsulta');
    expect(campos.map((c) => c.id)).not.toContain('v4-nueva-circuito');
    escribir('v4-nueva-fecha', '2026-09-01');
    escribir('v4-nueva-motivoConsulta', 'Control');
    escribir('v4-nueva-medico', 'Dra. Paz');
    escribir('v4-nueva-pas', '120');
    escribir('v4-nueva-pad', '80');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/4/atenciones');
    expect(pedido.request.body).toEqual({
      valores: {
        fecha: '2026-09-01',
        motivoConsulta: 'Control',
        medico: 'Dra. Paz',
        pas: '120',
        pad: '80',
      },
    });
    const nueva = {
      id: 'F1',
      orden: 1,
      fecha: '2026-09-01T00:00:00',
      cancelada: false,
      valores: { fecha: '2026-09-01', motivoConsulta: 'Control', medico: 'Dra. Paz' },
      imc: null,
    };
    pedido.flush({
      ...SALUD_FAMILIAR,
      vecesAtendido: 1,
      atencionesCargadas: 1,
      atenciones: [nueva],
    });
    await fixture.whenStable();
    expect(texto()).toContain('1 atención');
    expect(texto()).toContain('Control');

    await tocar('+ Nueva atención');
    await tocar('+ Turno cancelado');
    const cancelado = [...raiz().querySelectorAll('form input, form select, form textarea')];
    expect(cancelado.map((c) => c.id)).toEqual([
      'v4-nueva-fecha',
      'v4-nueva-motivoAusencia',
      'v4-nueva-observaciones',
    ]);
    escribir('v4-nueva-fecha', '2026-09-08');
    escribir('v4-nueva-motivoAusencia', 'Llovió');
    await guardar();
    expect(http.expectOne('/api/pacientes/7/ficha/4/atenciones').request.body).toEqual({
      valores: { fecha: '2026-09-08', motivoAusencia: 'Llovió', cancelado: 'Sí' },
    });
  });

  it('UPCM no pregunta por familiares afiliados', () => {
    expect(texto()).not.toContain('Familiares afiliados');
  });

  it('Salud Familiar guarda los familiares afiliados, y muestra los errores de cada uno', async () => {
    await verPrograma('SALUD_FAMILIAR');
    expect(texto()).toContain('¿Posee familiares que sean afiliados de ISSUNNE? Sin responder');
    await tocar('Modificar los familiares afiliados');
    await guardar();
    http.expectNone('/api/pacientes/7/ficha/4/familiares');
    expect(raiz().querySelector('#v4-familiares-posee-error')!.textContent).toContain('Respondé');

    campo('v4-familiares-si')!.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(campo('v4-familiares-0-nombre')).not.toBeNull();
    await guardar();
    http.expectNone('/api/pacientes/7/ficha/4/familiares');
    expect(raiz().querySelector('#v4-familiares-0-dni-error')!.textContent).toContain('Indicá');

    escribir('v4-familiares-0-nombre', ' Juan Prueba ');
    escribir('v4-familiares-0-dni', '20333444');
    await tocar('+ Agregar familiar');
    escribir('v4-familiares-1-nombre', 'Eva Prueba');
    escribir('v4-familiares-1-dni', '30111222');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/4/familiares');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({
      posee: true,
      lista: [
        { nombreCompleto: 'Juan Prueba', dni: '20333444' },
        { nombreCompleto: 'Eva Prueba', dni: '30111222' },
      ],
    });
    pedido.flush(
      {
        mensaje: 'Hay datos para corregir.',
        errores: { 'lista[1].dni': 'Es el DNI del paciente.' },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(raiz().querySelector('#v4-familiares-1-dni-error')!.textContent).toContain('Es el DNI');
    expect(campo('v4-familiares-1-nombre')!.value).toBe('Eva Prueba');

    await tocar('Quitar al familiar 2');
    await guardar();
    http.expectOne('/api/pacientes/7/ficha/4/familiares').flush({
      ...SALUD_FAMILIAR,
      familiares: {
        posee: true,
        lista: [{ familiarId: 1, nombreCompleto: 'Juan Prueba', dni: '20333444' }],
      },
    });
    await fixture.whenStable();
    expect(texto()).toContain('Se guardaron los familiares afiliados.');
    expect(texto()).toContain('Juan PruebaDNI 20.333.444');
  });

  it('responder que no tiene familiares envía la lista vacía', async () => {
    fixture.componentRef.setInput('programa', 'SALUD_FAMILIAR');
    await fixture.whenStable();
    await tocar('Modificar los familiares afiliados');
    campo('v4-familiares-si')!.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    escribir('v4-familiares-0-nombre', 'Juan');
    campo('v4-familiares-no')!.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(campo('v4-familiares-0-nombre')).toBeNull();
    await guardar();
    expect(http.expectOne('/api/pacientes/7/ficha/4/familiares').request.body).toEqual({
      posee: false,
      lista: [],
    });
  });

  it('borrar una atención pide confirmación', async () => {
    await tocar('2ª atención');
    await tocar('Borrar 2ª atención del 10/06/2026');
    expect(texto()).toContain('¿Borrar la 2ª atención del 10/06/2026?');
    await tocar('Sí, borrar');
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/atenciones/A1');
    expect(pedido.request.method).toBe('DELETE');
    pedido.flush({ ...UPCM, atenciones: UPCM.atenciones.slice(1) });
    await fixture.whenStable();
    expect(texto()).toContain('Se borró la atención.');
    expect(texto()).not.toContain('2ª atención');
  });

  it('carga un gasto en pesos y actualiza el total', async () => {
    await verPrograma('SALUD_FAMILIAR');
    expect(texto()).toContain('Gastos en estudios y atenciones: $ 1.500,50');
    await tocar('+ Nuevo gasto');
    await guardar();
    escribir('v4-gasto-fecha', '2026-09-01');
    escribir('v4-gasto-categoria', 'Mamografía');
    escribir('v4-gasto-importe', 'mucho');
    await guardar();
    expect(raiz().querySelector('#v4-gasto-importe-error')!.textContent).toContain(
      'solo el número',
    );
    escribir('v4-gasto-importe', '12.500');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/4/gastos');
    expect(pedido.request.body).toEqual({
      categoria: 'MAMOGRAFIA',
      fecha: '2026-09-01',
      importe: 12500,
      observaciones: null,
    });
    pedido.flush({ ...SALUD_FAMILIAR, totalGastos: 14000.5 });
    await fixture.whenStable();
    expect(texto()).toContain('Gastos en estudios y atenciones: $ 14.000,50');
  });

  it('UPCM también tiene gastos, separados en estudios y atenciones', async () => {
    expect(texto()).toContain('Gastos en estudios y atenciones: $ 0');
    expect(texto()).toContain('Todavía no hay gastos cargados.');
    await tocar('+ Nuevo gasto');
    const lista = campo('v3-gasto-categoria') as unknown as HTMLSelectElement;
    const grupos = [...lista.querySelectorAll('optgroup')].map(
      (g) => g.label + ': ' + [...g.querySelectorAll('option')].map((o) => o.value).join(', '),
    );
    expect(grupos).toEqual(['Estudios: Laboratorio, Fondo de ojo', 'Atenciones: Cardiología']);
    escribir('v3-gasto-fecha', '2026-09-01');
    escribir('v3-gasto-categoria', 'Cardiología');
    escribir('v3-gasto-importe', '15000');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/gastos');
    expect(pedido.request.body).toEqual({
      categoria: 'CARDIOLOGIA',
      fecha: '2026-09-01',
      importe: 15000,
      observaciones: null,
    });
    const gasto = (id: number, nombre: string, clase: 'ESTUDIO' | 'ATENCION', importe: number) => ({
      gastoId: id,
      fecha: '2026-09-01T00:00:00',
      categoria: nombre.toUpperCase(),
      importe,
      observaciones: null,
      nombre,
      clase,
    });
    pedido.flush({
      ...UPCM,
      gastos: [gasto(1, 'Cardiología', 'ATENCION', 15000), gasto(2, 'Laboratorio', 'ESTUDIO', 500)],
      totalGastos: 15500,
    });
    await fixture.whenStable();
    expect(texto()).toContain('Gastos en estudios y atenciones: $ 15.500');
    expect(texto()).toContain('Estudios: $ 500 · Atenciones: $ 15.000');
    // Primero los estudios.
    const titulos = [...raiz().querySelectorAll('h4')].map((h) => h.textContent!.trim());
    expect(titulos.indexOf('Estudios')).toBeLessThan(titulos.indexOf('Atenciones'));
  });

  it('un gasto conserva el estudio que se dejó de usar, pero no se elige en uno nuevo', async () => {
    await verPrograma('SALUD_FAMILIAR');
    fixture.componentRef.setInput('programa', 'SALUD_FAMILIAR');
    const conViejo: ProgramaFicha = {
      ...SALUD_FAMILIAR,
      gastos: [{ ...SALUD_FAMILIAR.gastos[0], categoria: 'RX', nombre: 'Radiografías' }],
      tiposDeGasto: [
        ...SALUD_FAMILIAR.tiposDeGasto,
        { codigo: 'RX', nombre: 'Radiografías', clase: 'ESTUDIO', activo: false },
      ],
    };
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(DetallePaciente);
    fixture.componentRef.setInput('id', '7');
    fixture.componentRef.setInput('programa', 'SALUD_FAMILIAR');
    await fixture.whenStable();
    http.expectOne('/api/pacientes/7/ficha').flush({ ...FICHA, programas: [UPCM, conViejo] });
    http.expectOne('/api/planillas/columnas').flush(COLUMNAS);
    await fixture.whenStable();

    await tocar('+ Nuevo gasto');
    const opciones = () =>
      [...raiz().querySelectorAll<HTMLOptionElement>('select option')].map((o) => o.value);
    expect(opciones()).not.toContain('Radiografías');
    await tocar('Cancelar');
    await tocar('Modificar el gasto de Radiografías');
    expect(opciones()).toContain('Radiografías');
    expect((campo('v4-gasto-8-categoria') as unknown as HTMLSelectElement).value).toBe(
      'Radiografías',
    );
    escribir('v4-gasto-8-importe', '2000');
    await guardar();
    expect(http.expectOne('/api/pacientes/7/ficha/4/gastos/8').request.body.categoria).toBe('RX');
  });

  it('al modificar un gasto importado conserva lo que no cambió', async () => {
    await verPrograma('SALUD_FAMILIAR');
    await tocar('Modificar el gasto de Laboratorio');
    escribir('v4-gasto-8-observaciones', 'Agosto');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/4/gastos/8');
    expect(pedido.request.body).toEqual({
      categoria: 'LABORATORIO',
      fecha: null,
      importe: 1500.5,
      observaciones: 'Agosto',
    });
  });

  it('pregunta si asistió desde el día del turno, y la respuesta se puede quitar', async () => {
    expect(texto()).toContain('¿Asistió a Nutrición el día 20/06/2026?');
    expect(texto()).toContain('Oftalmología Turno el 15/01/2099');
    expect(texto()).not.toContain('¿Asistió a Oftalmología');
    await tocar('Sí');
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/derivaciones/11');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({
      profesion: 'Nutrición',
      fechaTurno: '2026-06-20',
      asistio: true,
    });
    pedido.flush({ ...UPCM, derivaciones: [{ ...UPCM.derivaciones[0], asistio: true }] });
    await fixture.whenStable();
    expect(texto()).toContain('Se guardó la respuesta.');
    expect(boton('✓ Sí').getAttribute('aria-pressed')).toBe('true');
    await tocar('✓ Sí');
    expect(
      http.expectOne('/api/pacientes/7/ficha/3/derivaciones/11').request.body.asistio,
    ).toBeNull();
  });

  it('carga una derivación en Salud Familiar, y muestra los errores junto a cada dato', async () => {
    await verPrograma('SALUD_FAMILIAR');
    await tocar('+ Nueva derivación de Salud Familiar');
    const sugeridas = [...raiz().querySelectorAll('#v4-derivacion-sugerencias option')];
    expect(sugeridas.map((o) => o.getAttribute('value'))).toContain('Odontología');
    expect(sugeridas.map((o) => o.getAttribute('value')).slice(-3)).toEqual([
      'UPCM',
      'Salud Familiar Chaco',
      'UPCM Chaco',
    ]);
    await guardar();
    http.expectNone('/api/pacientes/7/ficha/4/derivaciones');
    expect(raiz().querySelector('#v4-derivacion-profesion-error')!.textContent).toContain('Indicá');
    escribir('v4-derivacion-profesion', ' UPCM ');
    escribir('v4-derivacion-fecha', '2026-09-01');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/4/derivaciones');
    expect(pedido.request.body).toEqual({
      profesion: 'UPCM',
      fechaTurno: '2026-09-01',
      asistio: null,
    });
    pedido.flush(
      {
        mensaje: 'Hay datos para corregir.',
        errores: { fechaTurno: 'Ya hay una derivación igual para ese día.' },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(raiz().querySelector('#v4-derivacion-fecha-error')!.textContent).toContain('Ya hay una');
    expect(campo('v4-derivacion-profesion')!.value).toBe(' UPCM ');
  });

  it('al pasar el turno a un día futuro se quita la respuesta, y borrar pide confirmación', async () => {
    await tocar('No');
    http
      .expectOne('/api/pacientes/7/ficha/3/derivaciones/11')
      .flush({ ...UPCM, derivaciones: [{ ...UPCM.derivaciones[0], asistio: false }] });
    await fixture.whenStable();
    await tocar('Modificar la derivación a Nutrición');
    expect(campo('v3-derivacion-fecha')!.value).toBe('2026-06-20');
    escribir('v3-derivacion-fecha', '2099-02-01');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/derivaciones/11');
    expect(pedido.request.body).toEqual({
      profesion: 'Nutrición',
      fechaTurno: '2099-02-01',
      asistio: null,
    });
    pedido.flush(UPCM);
    await fixture.whenStable();
    await tocar('Borrar la derivación a Nutrición');
    await tocar('Sí, borrar');
    const borrado = http.expectOne('/api/pacientes/7/ficha/3/derivaciones/11');
    expect(borrado.request.method).toBe('DELETE');
    borrado.flush({ ...UPCM, derivaciones: [] });
    await fixture.whenStable();
    expect(texto()).toContain('Se borró la derivación.');
  });

  it('da de baja en un programa, con la fecha y el motivo', async () => {
    await tocar('Dar de baja en UPCM');
    expect(campo('v3-baja-fecha')!.value).toBe(hoy());
    await guardar();
    http.expectNone('/api/pacientes/7/ficha/3/baja');
    expect(raiz().querySelector('#v3-baja-motivo-error')!.textContent).toContain('Indicá');
    escribir('v3-baja-fecha', '2026-05-01');
    escribir('v3-baja-motivo', ' Se mudó ');
    await guardar();
    let pedido = http.expectOne('/api/pacientes/7/ficha/3/baja');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ fecha: '2026-05-01', motivo: 'Se mudó' });
    pedido.flush(
      {
        mensaje: 'Hay datos para corregir.',
        errores: { fecha: 'No puede ser anterior al ingreso (01/06/2026).' },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(raiz().querySelector('#v3-baja-fecha-error')!.textContent).toContain('01/06/2026');
    expect(campo('v3-baja-motivo')!.value).toBe(' Se mudó ');
    escribir('v3-baja-fecha', '2026-09-01');
    await guardar();
    pedido = http.expectOne('/api/pacientes/7/ficha/3/baja');
    pedido.flush({
      ...UPCM,
      estado: 'INACTIVO',
      baja: { fecha: '2026-09-01T00:00:00', motivo: 'Se mudó' },
    });
    await fixture.whenStable();
    expect(texto()).toContain('De baja desde el 01/09/2026. Motivo: Se mudó');
    expect(texto()).toContain('Se dio de baja al paciente en UPCM');
    // En Salud Familiar sigue activo.
    await verPrograma('SALUD_FAMILIAR');
    expect(boton('Dar de baja en Salud Familiar')).toBeTruthy();
  });

  it('reactivar pide confirmación', async () => {
    await tocar('Dar de baja en UPCM');
    escribir('v3-baja-motivo', 'Error');
    await guardar();
    http.expectOne('/api/pacientes/7/ficha/3/baja').flush({
      ...UPCM,
      estado: 'INACTIVO',
      baja: { fecha: '2026-09-01T00:00:00', motivo: 'Error' },
    });
    await fixture.whenStable();
    await tocar('Reactivar en UPCM');
    http.expectNone('/api/pacientes/7/ficha/3/baja');
    await tocar('Sí, reactivar');
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/baja');
    expect(pedido.request.method).toBe('DELETE');
    pedido.flush(UPCM);
    await fixture.whenStable();
    expect(texto()).not.toContain('De baja');
    expect(texto()).toContain('El paciente está activo de nuevo en UPCM');
  });

  it('muestra la HbA1c vencida y cuándo había que repetirla', () => {
    expect(raiz().querySelector('app-hba1c .card-header')!.textContent!.trim()).toMatch(
      /^HbA1c\s*Vencida$/,
    );
    expect(texto()).toContain('Última: 7,4 % · medida el 10/06/2026 · fuera de meta');
    expect(texto()).toContain('Había que repetirla el 10/09/2026.');
    expect(texto()).toContain('Cada 3 meses, porque no está en meta.');
    expect(texto()).toContain('Meta: menor a 7 % (la de la sede)');
  });

  it('pone una meta propia de HbA1c: revisa los datos antes de enviarlos', async () => {
    await tocar('Poner una meta propia');
    await guardar();
    expect(texto()).toContain('Indicá la meta.');
    expect(texto()).toContain('Indicá por qué tiene otra meta');
    escribir('v3-hba1c-valor', 'ocho');
    escribir('v3-hba1c-motivo', ' Edad avanzada ');
    await guardar();
    expect(texto()).toContain('Escribí solo el número');
    escribir('v3-hba1c-valor', '2');
    await guardar();
    expect(texto()).toContain('Tiene que estar entre 3 y 25 %.');
    http.expectNone('/api/pacientes/7/ficha/3/meta-hba1c');

    escribir('v3-hba1c-valor', '8,5');
    await guardar();
    const pedido = http.expectOne('/api/pacientes/7/ficha/3/meta-hba1c');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ valor: 8.5, motivo: 'Edad avanzada' });
    pedido.flush({
      ...UPCM,
      metas: [
        ...UPCM.metas,
        {
          codigo: 'HBA1C',
          nombre: 'HbA1c',
          objetivo: 'menor a 8,5 %',
          medido: '7,4 %',
          fecha: '2026-06-10T00:00:00',
          alIngreso: false,
          cumple: true,
          propia: true,
        },
      ],
      hbA1c: {
        ...UPCM.hbA1c!,
        meta: 8.5,
        propia: true,
        motivo: 'Edad avanzada',
        enMeta: true,
        cadaMeses: 6,
        proxima: '2026-12-10T00:00:00',
      },
    });
    await fixture.whenStable();
    expect(texto()).toContain('Se guardó la meta propia de HbA1c.');
    expect(raiz().querySelector('app-hba1c .badge.bg-info')!.textContent).toBe(
      'Propia del paciente',
    );
    expect(texto()).toContain('Motivo: Edad avanzada · La de la sede es menor a 7 %.');
    expect(texto()).toContain('Meta: menor a 8,5 % (propia del paciente)');
    expect(texto()).toContain('Cada 6 meses, porque está en meta.');
    expect(campo('v3-hba1c-valor')).toBeNull();

    // Al cambiarla, el formulario trae la que tiene.
    await tocar('Cambiar la meta propia');
    expect(campo('v3-hba1c-valor')!.value).toBe('8,5');
    expect(campo('v3-hba1c-motivo')!.value).toBe('Edad avanzada');
    await tocar('Cancelar');

    await tocar('Usar la de la sede');
    http.expectNone('/api/pacientes/7/ficha/3/meta-hba1c');
    expect(texto()).toContain('¿Volver a la meta de la sede (menor a 7 %)?');
    await tocar('Sí, usar la de la sede');
    const quitar = http.expectOne('/api/pacientes/7/ficha/3/meta-hba1c');
    expect(quitar.request.body).toEqual({ valor: null, motivo: null });
    quitar.flush(UPCM);
    await fixture.whenStable();
    expect(texto()).toContain('Ahora vale la meta de HbA1c de la sede.');
    expect(texto()).not.toContain('Propia del paciente');
  });

  it('muestra en el campo el error que devuelve la API al guardar la meta', async () => {
    await tocar('Poner una meta propia');
    escribir('v3-hba1c-valor', '8');
    escribir('v3-hba1c-motivo', 'Edad');
    await guardar();
    http.expectOne('/api/pacientes/7/ficha/3/meta-hba1c').flush(
      {
        mensaje: 'Hay datos para corregir.',
        errores: { valor: 'Tiene que estar entre 3 y 25 %.' },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(campo('v3-hba1c-valor')!.classList).toContain('is-invalid');
    expect(texto()).toContain('Hay datos para corregir.');
  });

  it('en Salud Familiar no está la HbA1c', async () => {
    await verPrograma('SALUD_FAMILIAR');
    expect(texto()).not.toContain('Poner una meta propia');
    expect(raiz().querySelector('app-hba1c')).toBeNull();
  });

  it.each([
    ['12500', 12500],
    ['$ 12.500', 12500],
    ['12.500,5', 12500.5],
    ['1500.50', 1500.5],
    ['-5', null],
    ['doce', null],
    ['', null],
  ])('lee el importe "%s" como %s', (escrito, importe) => {
    expect(leerPesos(escrito)).toBe(importe);
  });
});
