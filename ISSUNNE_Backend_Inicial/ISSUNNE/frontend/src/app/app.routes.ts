import { Routes } from '@angular/router';

import { conClavePropia, conRol, conSesion, sinSesion } from './core/auth/auth.guards';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Iniciar sesión | ISSUNNE',
    canActivate: [sinSesion],
    loadComponent: () => import('./features/login/login').then((m) => m.Login),
  },
  {
    path: '',
    canActivate: [conSesion],
    canActivateChild: [conClavePropia],
    loadComponent: () => import('./layout/layout').then((m) => m.Layout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Inicio | ISSUNNE',
        loadComponent: () => import('./features/inicio/inicio').then((m) => m.Inicio),
      },
      {
        path: 'mi-contrasena',
        title: 'Mi contraseña | ISSUNNE',
        loadComponent: () =>
          import('./features/mi-contrasena/mi-contrasena').then((m) => m.MiContrasena),
      },
      {
        path: 'pacientes',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        children: [
          {
            path: '',
            pathMatch: 'full',
            title: 'Pacientes | ISSUNNE',
            loadComponent: () =>
              import('./features/pacientes/buscar-pacientes').then((m) => m.BuscarPacientes),
          },
          {
            path: 'nuevo',
            title: 'Nuevo paciente | ISSUNNE',
            loadComponent: () =>
              import('./features/pacientes/nuevo-paciente').then((m) => m.NuevoPaciente),
          },
          {
            path: ':id',
            title: 'Paciente | ISSUNNE',
            loadComponent: () =>
              import('./features/pacientes/detalle-paciente').then((m) => m.DetallePaciente),
          },
        ],
      },
      {
        path: 'usuarios',
        canActivate: [conRol('ADMINISTRADOR')],
        children: [
          {
            path: '',
            pathMatch: 'full',
            title: 'Usuarios | ISSUNNE',
            loadComponent: () =>
              import('./features/usuarios/lista-usuarios').then((m) => m.ListaUsuarios),
          },
          {
            path: 'nuevo',
            title: 'Nuevo usuario | ISSUNNE',
            loadComponent: () =>
              import('./features/usuarios/nuevo-usuario').then((m) => m.NuevoUsuario),
          },
        ],
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
