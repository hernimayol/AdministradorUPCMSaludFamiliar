import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-inicio',
  imports: [RouterLink],
  template: `
    <h1 class="mt-4">Hola, {{ auth.usuario()?.nombre }}</h1>
    <p class="text-muted mb-4">Elegí una sección para empezar.</p>
    <div class="row">
      @if (auth.tieneAlgunRol(['SALUD_FAMILIAR', 'UPCM'])) {
        <div class="col-md-6 col-xl-4">
          <div class="card mb-4">
            <div class="card-body">
              <h2 class="h5">Pacientes</h2>
              <p>Buscar y registrar pacientes de tus programas.</p>
              <a class="btn btn-primary" routerLink="/pacientes">Ir a pacientes</a>
            </div>
          </div>
        </div>
      }
      @if (auth.tieneAlgunRol(['ADMINISTRADOR'])) {
        <div class="col-md-6 col-xl-4">
          <div class="card mb-4">
            <div class="card-body">
              <h2 class="h5">Usuarios</h2>
              <p>Crear usuarios y administrar sus roles.</p>
              <a class="btn btn-primary" routerLink="/usuarios">Ir a usuarios</a>
            </div>
          </div>
        </div>
      }
    </div>
  `,
})
export class Inicio {
  protected readonly auth = inject(AuthService);
}
