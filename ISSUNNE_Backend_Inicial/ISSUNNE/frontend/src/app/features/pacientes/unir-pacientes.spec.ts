import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { Paciente, Union } from './pacientes.models';
import { UnirPacientes } from './unir-pacientes';

const persona = (pacienteId: number, nombre: string): Paciente => ({
  pacienteId,
  dni: null,
  dniValidado: false,
  nombre,
  apellido: 'Prueba',
  fechaNacimiento: null,
  sexo: null,
  telefono: null,
  email: null,
  programas: [],
});
const UNION: Union = {
  impedimento: null,
  distintos: [{ dato: 'Teléfono', queda: '379 1', seDescarta: '379 2' }],
  programas: [
    {
      codigo: 'UPCM',
      sede: 'CORRIENTES',
      seJunta: true,
      atenciones: 3,
      gastos: 0,
      derivaciones: 1,
      repetidos: 1,
    },
  ],
};

describe('UnirPacientes', () => {
  let http: HttpTestingController;
  async function abrir() {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(UnirPacientes);
    fixture.componentRef.setInput('id', '7');
    fixture.componentRef.setInput('programa', 'UPCM');
    const raiz = fixture.nativeElement as HTMLElement;
    const boton = (texto: string) =>
      [...raiz.querySelectorAll('button')].find((b) => b.textContent!.trim() === texto);
    const listo = () => fixture.whenStable();
    await listo();
    http.expectOne('/api/pacientes/7/ficha').flush(persona(7, 'Ana'));
    http.expectOne('/api/pacientes?nombre=Prueba').flush([persona(7, 'Ana'), persona(8, 'Anita')]);
    await listo();
    return { raiz, boton, listo };
  }

  beforeEach(() => sessionStorage.clear());

  it('busca la repetida, muestra qué cambia y une solo si se confirma', async () => {
    const { raiz, boton, listo } = await abrir();
    const ir = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    // La misma ficha no se ofrece.
    expect(raiz.querySelectorAll('li').length).toBe(1);
    boton('Comparar')!.click();
    http.expectOne('/api/pacientes/7/unir/8').flush(UNION);
    await listo();
    expect(raiz.querySelector('tbody')!.textContent).toContain('379 2');
    expect(raiz.querySelector('ul')!.textContent).toContain('3 atenciones y 1 derivación.');
    expect(raiz.querySelector('ul')!.textContent).toContain('1 ya estaba en las dos');
    expect(boton('Unir las fichas')!.disabled).toBe(true);

    raiz.querySelector<HTMLInputElement>('#confirmado')!.click();
    await listo();
    // Al cambiar cuál queda, hay que confirmar otra vez.
    boton('Que quede la otra')!.click();
    http.expectOne('/api/pacientes/8/unir/7').flush(UNION);
    await listo();
    expect(boton('Unir las fichas')!.disabled).toBe(true);
    raiz.querySelector<HTMLInputElement>('#confirmado')!.click();
    await listo();
    boton('Unir las fichas')!.click();
    const pedido = http.expectOne('/api/pacientes/8/unir/7');
    expect(pedido.request.method).toBe('POST');
    pedido.flush(null);
    expect(ir.mock.calls[0][0]).toEqual(['/pacientes', 'upcm', 8]);
  });

  it('si no se pueden unir, dice por qué y no ofrece hacerlo', async () => {
    const { raiz, boton, listo } = await abrir();
    boton('Comparar')!.click();
    http.expectOne('/api/pacientes/7/unir/8').flush({ ...UNION, impedimento: 'Son dos personas.' });
    await listo();
    expect(raiz.querySelector('[role=alert]')!.textContent).toContain('Son dos personas.');
    expect(boton('Unir las fichas')).toBeUndefined();
    // Después de intercambiarlas, "Elegir otra ficha" vuelve a la del principio.
    boton('Que quede la otra')!.click();
    http.expectOne('/api/pacientes/8/unir/7').flush(UNION);
    await listo();
    boton('Elegir otra ficha')!.click();
    await listo();
    expect(raiz.querySelector('p strong')!.textContent).toBe('Prueba, Ana');
  });

  it('muestra el error de la API sin perder la búsqueda', async () => {
    const { raiz, boton, listo } = await abrir();
    boton('Comparar')!.click();
    http
      .expectOne('/api/pacientes/7/unir/8')
      .flush({ mensaje: 'Solo el general.' }, { status: 403, statusText: 'Forbidden' });
    await listo();
    expect(raiz.querySelector('[role=alert]')!.textContent).toContain('Solo el general.');
    expect(boton('Comparar')).toBeDefined();
  });
});
