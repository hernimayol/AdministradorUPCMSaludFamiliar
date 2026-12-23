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
      @if (auth.sedes().length > 0) {
        <div class="col-md-6 col-xl-4">
          <div class="card mb-4">
            <div class="card-body">
              <h2 class="h5">Pacientes</h2>
              <p>Buscar y registrar pacientes. Cada programa por separado.</p>
              <div class="d-flex flex-wrap gap-2">
                <a class="btn btn-primary" routerLink="/pacientes/upcm">UPCM</a>
                <a class="btn btn-primary" routerLink="/pacientes/salud-familiar">Salud Familiar</a>
              </div>
            </div>
          </div>
        </div>
        <div class="col-md-6 col-xl-4">
          <div class="card mb-4">
            <div class="card-body">
              <h2 class="h5">Gráficos</h2>
              <p>
                Atenciones, turnos cancelados, gastos, ingresos, bajas y derivaciones de cada
                programa, y las metas de UPCM.
              </p>
              <div class="d-flex flex-wrap gap-2">
                <a class="btn btn-primary" routerLink="/graficos/upcm">UPCM</a>
                <a class="btn btn-primary" routerLink="/graficos/salud-familiar">Salud Familiar</a>
              </div>
            </div>
          </div>
        </div>
        <div class="col-md-6 col-xl-4">
          <div class="card mb-4">
            <div class="card-body">
              <h2 class="h5">Metas</h2>
              <p>Ver y cambiar las metas de presión, LDL y las demás mediciones de UPCM.</p>
              <a class="btn btn-primary" routerLink="/metas">Ir a metas</a>
            </div>
          </div>
        </div>
        <div class="col-md-6 col-xl-4">
          <div class="card mb-4">
            <div class="card-body">
              <h2 class="h5">Estudios y atenciones</h2>
              <p>
                Agregar o cambiar los estudios y las atenciones que se eligen al cargar un gasto.
              </p>
              <a class="btn btn-primary" routerLink="/tipos-gasto">Ir a la lista</a>
            </div>
          </div>
        </div>
        <div class="col-md-6 col-xl-4">
          <div class="card mb-4">
            <div class="card-body">
              <h2 class="h5">Importar y exportar</h2>
              <p>Cargar pacientes desde un Excel, o descargar los de una sede.</p>
              <a class="btn btn-primary" routerLink="/planillas">Ir a planillas</a>
            </div>
          </div>
        </div>
        <div class="col-md-6 col-xl-4">
          <div class="card mb-4">
            <div class="card-body">
              <h2 class="h5">Auditoría</h2>
              <p>Ver quién cargó, modificó, borró o vio cada dato.</p>
              <a class="btn btn-primary" routerLink="/auditoria">Ir a auditoría</a>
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
