import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { Rol } from '../core/auth/auth.models';
import { Perfil } from './perfil';

@Component({ template: '' })
class Vacia {}

describe('Perfil', () => {
  let fixture: ComponentFixture<Perfil>;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const boton = () => raiz().querySelector<HTMLButtonElement>('button')!;
  const opciones = () =>
    [...raiz().querySelectorAll('.opciones a, .opciones button')].map((o) =>
      o.textContent!.replace(/\s+/g, ' ').trim(),
    );

  async function crear(roles: Rol[], debeCambiarPassword = false) {
    sessionStorage.setItem(
      'issunne.sesion',
      JSON.stringify({
        token: 't',
        expira: new Date(Date.now() + 3_600_000).toISOString(),
        usuario: {
          usuarioId: 7,
          nombre: 'Ana Pérez',
          email: 'ana@b.local',
          activo: true,
          debeCambiarPassword,
          roles,
        },
      }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'login', component: Vacia },
          { path: 'auditoria', component: Vacia },
          { path: 'mi-contrasena', component: Vacia },
        ]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    fixture = TestBed.createComponent(Perfil);
    document.body.appendChild(fixture.nativeElement);
    await fixture.whenStable();
  }

  beforeEach(() => sessionStorage.clear());
  afterEach(() => fixture.nativeElement.remove());

  it('muestra el nombre y las iniciales, y al abrir los datos de la cuenta', async () => {
    await crear(['CORRIENTES']);
    expect(boton().textContent!.replace(/\s+/g, ' ').trim()).toBe('Ana PérezAP');
    expect(boton().getAttribute('aria-label')).toBe('Mi cuenta: Ana Pérez');
    boton().click();
    await fixture.whenStable();
    const datos = raiz().querySelector('.datos')!.textContent!.replace(/\s+/g, ' ');
    expect(datos).toContain('Ana Pérez');
    expect(datos).toContain('ana@b.local');
    expect(datos).toContain('Corrientes');
    expect(opciones()).toEqual([
      'Configuración Cambiar mi contraseña',
      'Mi actividad Lo que cargué, cambié o vi',
      'Cerrar sesión',
    ]);
  });

  it('"Mi actividad" abre la auditoría de su usuario', async () => {
    await crear(['ADMINISTRADOR']);
    boton().click();
    await fixture.whenStable();
    const enlace = [...raiz().querySelectorAll<HTMLAnchorElement>('.opciones a')][1];
    expect(enlace.getAttribute('href')).toBe('/auditoria?usuario=7');
    enlace.click();
    await fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/auditoria?usuario=7');
    expect(raiz().querySelector('#panel-perfil')).toBeNull();
  });

  it('con la contraseña provisoria solo ofrece cambiarla y salir', async () => {
    await crear(['CHACO'], true);
    boton().click();
    await fixture.whenStable();
    expect(opciones()).toEqual(['Configuración Cambiar mi contraseña', 'Cerrar sesión']);
  });

  it('cierra la sesión', async () => {
    await crear(['CHACO']);
    boton().click();
    await fixture.whenStable();
    [...raiz().querySelectorAll<HTMLButtonElement>('.opciones button')].at(-1)!.click();
    await fixture.whenStable();
    expect(sessionStorage.getItem('issunne.sesion')).toBeNull();
    expect(TestBed.inject(Router).url).toBe('/login');
  });

  it('se cierra al tocar afuera', async () => {
    await crear(['CHACO']);
    boton().click();
    await fixture.whenStable();
    document.body.click();
    await fixture.whenStable();
    expect(raiz().querySelector('#panel-perfil')).toBeNull();
  });
});
