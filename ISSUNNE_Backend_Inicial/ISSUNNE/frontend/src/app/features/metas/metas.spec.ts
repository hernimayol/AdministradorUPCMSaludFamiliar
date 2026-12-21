import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Sede } from '../../core/auth/auth.models';
import { Metas } from './metas';
import { leerLimite, Limite, MetasDeSede } from './metas.models';

const limite = (codigo: string, valor: number, entero = false): Limite => ({
  codigo,
  titulo: codigo,
  valor,
  minimo: 1,
  maximo: 1000,
  entero,
});

const metas = (sede: Sede, ldl = 70): MetasDeSede => ({
  sede,
  metas: [
    {
      codigo: 'PRESION',
      nombre: 'Presión arterial',
      unidad: 'mmHg',
      esMinimo: false,
      objetivo: 'menor a 130/80 mmHg',
      limites: [limite('PAS', 130, true), limite('PAD', 80, true)],
    },
    {
      codigo: 'LDL',
      nombre: 'LDL',
      unidad: 'mg/dL',
      esMinimo: false,
      objetivo: `menor a ${ldl} mg/dL`,
      limites: [limite('LDL', ldl)],
    },
  ],
});

describe('Metas', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<Metas>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const campo = (id: string) => raiz().querySelector<HTMLInputElement>(`#${id}`)!;

  async function escribir(id: string, valor: string) {
    campo(id).value = valor;
    campo(id).dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function guardar(formulario = 0) {
    raiz()
      .querySelectorAll('form')
      [formulario].dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  }

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Metas);
    await fixture.whenStable();
    http.expectOne('/api/metas').flush([metas('CORRIENTES'), metas('CHACO', 80)]);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('cada sede tiene su formulario y se guarda sola, con lo que cambió', async () => {
    expect(campo('CORRIENTES-LDL').value).toBe('70');
    expect(campo('CHACO-LDL').value).toBe('80');
    await escribir('CHACO-LDL', '75,5');
    await escribir('CHACO-PAS', '130');
    await guardar(1);
    const pedido = http.expectOne('/api/metas/CHACO');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ valores: { LDL: 75.5 } });
    pedido.flush(metas('CHACO', 75.5));
    await fixture.whenStable();
    expect(raiz().textContent).toContain('Se guardaron las metas de Chaco');
    expect(campo('CHACO-LDL').value).toBe('75,5');
    expect(campo('CORRIENTES-LDL').value).toBe('70');
  });

  it('no envía nada si no hay cambios o hay algo mal escrito', async () => {
    await guardar();
    expect(raiz().textContent).toContain('No cambiaste ninguna meta');
    await escribir('CORRIENTES-PAS', '130,5');
    await guardar();
    expect(campo('CORRIENTES-PAS').classList).toContain('is-invalid');
    expect(raiz().textContent).toContain('Tiene que ser un número entero');
  });

  it('muestra el error de la API en su campo, sin perder lo escrito', async () => {
    await escribir('CORRIENTES-PAD', '140');
    await guardar();
    http
      .expectOne('/api/metas/CORRIENTES')
      .flush(
        { mensaje: 'Hay datos para corregir.', errores: { PAD: 'Tiene que ser menor.' } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();
    expect(raiz().querySelector('#CORRIENTES-PAD-error')!.textContent).toBe('Tiene que ser menor.');
    expect(campo('CORRIENTES-PAD').value).toBe('140');
  });

  it.each([
    ['70', 70],
    [' 70,5 ', 70.5],
    ['70.25', 70.25],
    ['', 'Indicá un número.'],
    ['1.500', 'Escribí solo el número, sin puntos de miles.'],
    ['-5', 'Escribí solo el número, sin puntos de miles.'],
    ['0', 'Tiene que estar entre 1 y 1000.'],
  ])('lee "%s"', (texto, esperado) => {
    expect(leerLimite(texto, limite('LDL', 70))).toBe(esperado);
  });
});
