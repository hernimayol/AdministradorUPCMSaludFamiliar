import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Auditoria } from './auditoria';
import { mostrarFechaYHora, mostrarQue, RegistroAuditoria } from './auditoria.models';

const registro = (id: number, otros: Partial<RegistroAuditoria> = {}): RegistroAuditoria => ({
  id,
  fecha: '2026-12-21T13:42:00Z',
  usuario: 'Ana Admin',
  accion: 'MODIFICACION',
  que: 'Derivación',
  sobre: 'Prueba, Persona',
  pacienteId: 7,
  sede: 'CORRIENTES',
  datos: [{ dato: '¿Asistió?', antes: null, despues: 'Sí' }],
  ...otros,
});

describe('Auditoría', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<Auditoria>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const texto = () => raiz().textContent!.replace(/\s+/g, ' ');
  const pedido = () => http.expectOne((r) => r.url === '/api/auditoria');

  function elegir(id: string, valor: string) {
    const control = raiz().querySelector<HTMLInputElement>(`#${id}`)!;
    control.value = valor;
    control.dispatchEvent(new Event(control.tagName === 'SELECT' ? 'change' : 'input'));
  }

  async function filtrar() {
    raiz()
      .querySelector('form')!
      .dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
  }

  async function abrir(paciente?: string) {
    fixture = TestBed.createComponent(Auditoria);
    fixture.componentRef.setInput('paciente', paciente);
    await fixture.whenStable();
    http.expectOne('/api/auditoria/usuarios').flush([{ usuarioId: 3, nombre: 'Ana Admin' }]);
    await fixture.whenStable();
  }

  function iniciarSesion(rol: string) {
    sessionStorage.setItem(
      'issunne.sesion',
      JSON.stringify({
        token: 't',
        expira: new Date(Date.now() + 3_600_000).toISOString(),
        usuario: { usuarioId: 1, nombre: 'Ana', email: 'a@b.local', activo: true, roles: [rol] },
      }),
    );
  }

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('empieza con los cambios, y muestra el valor anterior y el nuevo', async () => {
    await abrir();
    const p = pedido();
    expect(p.request.params.getAll('accion')).toEqual(['ALTA', 'MODIFICACION', 'BAJA']);
    p.flush({
      registros: [
        registro(9),
        registro(8, {
          accion: 'ALTA',
          usuario: null,
          que: 'Usuario',
          sobre: 'Otro',
          pacienteId: null,
        }),
      ],
      siguiente: null,
    });
    await fixture.whenStable();
    expect(texto()).toContain('21/12/2026 10:42 · Ana Admin');
    expect(texto()).toContain('Modificó Derivación · Prueba, Persona ¿Asistió?: vacío');
    expect(raiz().querySelector('li a')!.getAttribute('href')).toBe('/pacientes/7');
    expect(texto()).toContain('El sistema');
    expect(raiz().querySelectorAll('details')).toHaveLength(1);
    expect(texto()).not.toContain('Ver más');
  });

  it('el administrador general puede ver cuándo se borraron los registros vencidos', async () => {
    iniciarSesion('ADMINISTRADOR');
    await abrir();
    pedido().flush({ registros: [], siguiente: null });
    await fixture.whenStable();
    elegir('ver', 'vencidos');
    await filtrar();
    const p = pedido();
    expect(p.request.params.getAll('accion')).toEqual(['DEPURACION']);
    p.flush({
      registros: [
        registro(5, {
          accion: 'DEPURACION',
          usuario: null,
          que: 'Auditoría',
          sobre: null,
          pacienteId: null,
          sede: null,
          datos: [{ dato: 'Cargas', antes: null, despues: '3 anteriores al 23/12/2016' }],
        }),
      ],
      siguiente: null,
    });
    await fixture.whenStable();
    expect(texto()).toContain('El sistema');
    expect(texto()).toContain('Borró lo vencido Auditoría Cargas: 3 anteriores al 23/12/2016');
  });

  it('una sede no tiene la opción de los registros vencidos', async () => {
    iniciarSesion('CORRIENTES');
    await abrir();
    pedido().flush({ registros: [], siguiente: null });
    const opciones = [...raiz().querySelectorAll('#ver option')].map((o) =>
      o.getAttribute('value'),
    );
    expect(opciones).not.toContain('vencidos');
    expect(opciones).toContain('todo');
  });

  it('"Ver más" agrega los anteriores con los filtros aplicados, no con los que se están tocando', async () => {
    await abrir();
    pedido().flush({ registros: [registro(9)], siguiente: 9 });
    await fixture.whenStable();
    elegir('usuario', '3');
    elegir('desde', '2026-12-01');
    elegir('ver', 'bajas');
    await filtrar();
    let p = pedido();
    expect(p.request.params.toString()).toBe('accion=BAJA&usuarioId=3&desde=2026-12-01');
    p.flush({ registros: [registro(6)], siguiente: 6 });
    await fixture.whenStable();
    elegir('ver', 'todo');
    [...raiz().querySelectorAll('button')].find((b) => b.textContent!.includes('Ver más'))!.click();
    await fixture.whenStable();
    p = pedido();
    expect(p.request.params.toString()).toBe('accion=BAJA&usuarioId=3&desde=2026-12-01&antesDe=6');
    p.flush({ registros: [registro(4)], siguiente: null });
    await fixture.whenStable();
    expect(raiz().querySelectorAll('.list-group-item')).toHaveLength(2);
  });

  it('de un paciente muestra todo, y se puede volver a ver los demás', async () => {
    await abrir('7');
    const p = pedido();
    expect(p.request.params.toString()).toBe('pacienteId=7');
    p.flush({ registros: [registro(9)], siguiente: null });
    await fixture.whenStable();
    expect(texto()).toContain('Mostrando solo lo de Prueba, Persona');
    fixture.componentRef.setInput('paciente', undefined);
    await fixture.whenStable();
    expect(pedido().request.params.has('pacienteId')).toBe(false);
  });

  it('"Mi actividad" muestra todo lo de ese usuario', async () => {
    iniciarSesion('CORRIENTES');
    fixture = TestBed.createComponent(Auditoria);
    fixture.componentRef.setInput('usuario', '3');
    await fixture.whenStable();
    http.expectOne('/api/auditoria/usuarios').flush([{ usuarioId: 3, nombre: 'Ana Admin' }]);
    await fixture.whenStable();
    const p = pedido();
    expect(p.request.params.toString()).toBe('usuarioId=3');
    p.flush({ registros: [], siguiente: null });
    await fixture.whenStable();
    expect(raiz().querySelector<HTMLSelectElement>('#usuario')!.value).toBe('3');
    expect(raiz().querySelector<HTMLSelectElement>('#ver')!.value).toBe('todo');
  });

  it('avisa si las fechas están al revés o si no hay registros', async () => {
    await abrir();
    pedido().flush({ registros: [], siguiente: null });
    await fixture.whenStable();
    expect(texto()).toContain('No hay registros con esos filtros');
    elegir('desde', '2026-12-10');
    elegir('hasta', '2026-12-01');
    await filtrar();
    http.expectNone((r) => r.url === '/api/auditoria');
    expect(texto()).toContain('no puede ser posterior');
  });

  it('muestra la hora de Argentina y nombra lo que se vio o se exportó', () => {
    expect(mostrarFechaYHora('2026-12-22T02:05:00Z')).toBe('21/12/2026 23:05');
    expect(mostrarQue(registro(1, { accion: 'CONSULTA', que: 'Datos personales' }))).toBe('Ficha');
    expect(
      mostrarQue(registro(1, { accion: 'CONSULTA', que: 'Auditoría', pacienteId: null })),
    ).toBe('Auditoría');
    expect(mostrarQue(registro(1, { accion: 'EXPORTACION' }))).toBe('Pacientes de Corrientes');
  });
});
