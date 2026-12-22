import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Rol, Sede } from '../../core/auth/auth.models';
import { CodigoPrograma } from '../pacientes/pacientes.models';
import { TiposGasto } from './tipos-gasto';
import { TipoGastoSede } from './tipos-gasto.models';

const tipo = (
  sede: Sede,
  programa: CodigoPrograma,
  nombre: string,
  clase: 'ESTUDIO' | 'ATENCION' = 'ESTUDIO',
  activo = true,
): TipoGastoSede => ({
  sede,
  programa,
  codigo: nombre.toUpperCase(),
  nombre,
  clase,
  activo,
});

const TIPOS = [
  tipo('CORRIENTES', 'UPCM', 'Laboratorio'),
  tipo('CORRIENTES', 'UPCM', 'Cardiología', 'ATENCION'),
  tipo('CORRIENTES', 'UPCM', 'Ergometría', 'ESTUDIO', false),
  tipo('CORRIENTES', 'SALUD_FAMILIAR', 'Mamografía'),
  tipo('CHACO', 'UPCM', 'Holter'),
];

describe('Estudios y atenciones', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<TiposGasto>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ');
  const campo = (id: string) => raiz().querySelector<HTMLInputElement>(`#${id}`)!;
  const tarjeta = (titulo: string) =>
    [...raiz().querySelectorAll<HTMLElement>('.card')].find((c) =>
      c.querySelector('.card-header')!.textContent!.includes(titulo),
    )!;

  async function abrir(rol: Rol, tipos = TIPOS) {
    sessionStorage.setItem(
      'issunne.sesion',
      JSON.stringify({
        token: 't',
        expira: new Date(Date.now() + 3_600_000).toISOString(),
        usuario: { usuarioId: 1, nombre: 'Ana', email: 'a@b.local', activo: true, roles: [rol] },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(TiposGasto);
    await fixture.whenStable();
    http
      .expectOne('/api/tipos-gasto')
      .flush(tipos.filter((t) => rol === 'ADMINISTRADOR' || t.sede === rol));
    await fixture.whenStable();
  }

  async function tocar(dentro: HTMLElement, nombre: string) {
    const boton = [...dentro.querySelectorAll('button')].find((b) =>
      (b.getAttribute('aria-label') ?? b.textContent!).trim().startsWith(nombre),
    );
    if (!boton) throw new Error(`No está el botón ${nombre}`);
    boton.click();
    await fixture.whenStable();
  }

  async function escribir(id: string, valor: string) {
    campo(id).value = valor;
    campo(id).dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function enviar(formulario: HTMLFormElement) {
    formulario.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  }

  beforeEach(() => sessionStorage.clear());
  afterEach(() => http.verify());

  it('una sede ve solo su lista, separada en estudios y atenciones', async () => {
    await abrir('CORRIENTES');
    expect(raiz().querySelectorAll('h2')).toHaveLength(0);
    const upcm = tarjeta('UPCM');
    expect(upcm.querySelector('.card-header')!.textContent!.trim()).toBe('UPCM');
    const lista = (n: number) =>
      [...upcm.querySelectorAll('ul')[n].querySelectorAll('li')].map((li) =>
        li.textContent!.replace(/\s+/g, ' ').trim(),
      );
    expect(lista(0)[0]).toContain('Laboratorio');
    expect(lista(0)[1]).toContain('Ergometría No se usa');
    expect(lista(0)[1]).toContain('Volver a usar');
    expect(lista(1)[0]).toContain('Cardiología');
    expect(tarjeta('Salud Familiar').textContent).toContain('Todavía no hay ninguno.');
    expect(texto()).not.toContain('Holter');
  });

  it('el administrador ve las dos sedes', async () => {
    await abrir('ADMINISTRADOR');
    expect([...raiz().querySelectorAll('h2')].map((h) => h.textContent!.trim())).toEqual([
      'Sede Corrientes',
      'Sede Chaco',
    ]);
    expect(tarjeta('UPCM en Chaco').textContent).toContain('Holter');
  });

  it('agrega uno, con el nombre y si es estudio o atención', async () => {
    await abrir('CORRIENTES');
    const upcm = tarjeta('UPCM');
    const formulario = upcm.querySelector<HTMLFormElement>('form')!;
    await enviar(formulario);
    expect(upcm.textContent).toContain('Indicá el nombre.');
    expect(upcm.textContent).toContain('Indicá si es un estudio o una atención.');
    await escribir('CORRIENTES-UPCM-nuevo', '  Kinesiología ');
    campo('CORRIENTES-UPCM-ATENCION').click();
    await fixture.whenStable();
    await enviar(formulario);
    const pedido = http.expectOne('/api/tipos-gasto');
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toEqual({
      sede: 'CORRIENTES',
      programa: 'UPCM',
      nombre: 'Kinesiología',
      clase: 'ATENCION',
    });
    pedido.flush(tipo('CORRIENTES', 'UPCM', 'Kinesiología', 'ATENCION'));
    await fixture.whenStable();
    expect(upcm.textContent).toContain('Se agregó Kinesiología.');
    expect(upcm.querySelectorAll('ul')[1].textContent).toContain('Kinesiología');
    expect(campo('CORRIENTES-UPCM-nuevo').value).toBe('');
    // La de Salud Familiar no cambió.
    expect(tarjeta('Salud Familiar').textContent).not.toContain('Kinesiología');
  });

  it('muestra el error de la API junto al nombre', async () => {
    await abrir('CORRIENTES');
    const upcm = tarjeta('UPCM');
    await escribir('CORRIENTES-UPCM-nuevo', 'laboratorio');
    campo('CORRIENTES-UPCM-ESTUDIO').click();
    await enviar(upcm.querySelector('form')!);
    http
      .expectOne('/api/tipos-gasto')
      .flush(
        { mensaje: 'Hay datos para corregir.', errores: { nombre: 'Ya hay uno con ese nombre.' } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();
    expect(raiz().querySelector('#CORRIENTES-UPCM-nuevo-error')!.textContent).toContain(
      'Ya hay uno con ese nombre.',
    );
  });

  it('cambia el nombre y deja de usar', async () => {
    await abrir('CORRIENTES');
    const upcm = tarjeta('UPCM');
    await tocar(upcm, 'Cambiar el nombre de Laboratorio');
    await escribir('CORRIENTES-UPCM-LABORATORIO', 'Laboratorio de rutina');
    await enviar(upcm.querySelector('form')!);
    let pedido = http.expectOne('/api/tipos-gasto/CORRIENTES/UPCM/LABORATORIO');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ nombre: 'Laboratorio de rutina', activo: true });
    pedido.flush({ ...TIPOS[0], nombre: 'Laboratorio de rutina' });
    await fixture.whenStable();
    expect(upcm.textContent).toContain('Ahora se llama Laboratorio de rutina.');
    expect(campo('CORRIENTES-UPCM-LABORATORIO')).toBeNull();

    await tocar(upcm, 'Dejar de usar Cardiología');
    pedido = http.expectOne('/api/tipos-gasto/CORRIENTES/UPCM/CARDIOLOG%C3%8DA');
    expect(pedido.request.body).toEqual({ nombre: 'Cardiología', activo: false });
    pedido.flush({ ...TIPOS[1], activo: false });
    await fixture.whenStable();
    expect(upcm.textContent).toContain('Cardiología ya no se puede elegir en gastos nuevos.');
    expect(upcm.querySelectorAll('ul')[1].textContent).toContain('No se usa');
  });
});
