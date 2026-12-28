import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { ControlHbA1c, ProgramaFicha } from './ficha.models';
import { HbA1c, leerNumero } from './hba1c';

const CONTROL: ControlHbA1c = {
  meta: 7,
  metaSede: 7,
  propia: false,
  motivo: null,
  ultima: 6.2,
  fecha: '2026-07-10T00:00:00',
  alIngreso: false,
  enMeta: true,
  cadaMeses: 6,
  proxima: '2027-01-10T00:00:00',
  estado: 'PROXIMA',
};

describe('HbA1c de la ficha', () => {
  async function mostrar(
    control: Partial<ControlHbA1c> | null,
    otros: Partial<ProgramaFicha> = {},
  ) {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(HbA1c);
    fixture.componentRef.setInput('pacienteId', 7);
    fixture.componentRef.setInput('programa', {
      vinculoId: 3,
      baja: null,
      hbA1c: control && { ...CONTROL, ...control },
      ...otros,
    } as ProgramaFicha);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).textContent!.replace(/\s+/g, ' ');
  }

  it.each<[string, Partial<ControlHbA1c>, Partial<ProgramaFicha>, string[]]>([
    [
      'vence pronto',
      {},
      {},
      ['Vence pronto', 'Hay que repetirla el 10/01/2027.', 'Cada 6 meses, porque está en meta.'],
    ],
    [
      'al día',
      { estado: 'AL_DIA', enMeta: false, cadaMeses: 3, proxima: '2027-03-01T00:00:00' },
      {},
      ['Al día', 'Próxima: 01/03/2027.', 'Cada 3 meses, porque no está en meta.'],
    ],
    [
      'dato de ingreso',
      { estado: 'AL_DIA', alIngreso: true },
      {},
      ['6,2 % · dato de ingreso 10/07/2026 · en meta'],
    ],
    [
      'nunca se midió',
      {
        estado: 'SIN_DATO',
        ultima: null,
        fecha: null,
        enMeta: null,
        cadaMeses: null,
        proxima: null,
      },
      {},
      ['Sin dato', 'Última: nunca se midió', 'Tiene DM2 y no tiene ninguna HbA1c cargada.'],
    ],
    [
      'sin fecha',
      { estado: 'SIN_DATO', fecha: null, proxima: null },
      {},
      ['· sin fecha', 'La última se cargó sin fecha: no se puede saber cuándo repetirla.'],
    ],
    [
      'sin DM2',
      { estado: 'NO_CORRESPONDE', cadaMeses: null, proxima: null },
      {},
      ['No corresponde', 'No se calcula cuándo repetirla: es para pacientes con DM2.'],
    ],
    [
      'de baja',
      { estado: 'NO_CORRESPONDE', proxima: null },
      { baja: { fecha: '2026-11-01T00:00:00', motivo: 'Se mudó' } },
      ['Está de baja: no se calcula cuándo repetirla.'],
    ],
  ])('%s', async (_, control, otros, esperado) => {
    const texto = await mostrar(control, otros);
    for (const parte of esperado) expect(texto).toContain(parte);
    if (control.estado === 'NO_CORRESPONDE') expect(texto).not.toContain('Cada ');
  });

  it('sin el dato de la API no muestra nada', async () => {
    expect((await mostrar(null)).trim()).toBe('');
  });

  it.each([
    ['7', 7],
    ['7,5', 7.5],
    [' 8.25 ', 8.25],
    ['-1', null],
    ['siete', null],
    ['', null],
  ])('lee "%s" como %s', (escrito, numero) => {
    expect(leerNumero(escrito)).toBe(numero);
  });
});
