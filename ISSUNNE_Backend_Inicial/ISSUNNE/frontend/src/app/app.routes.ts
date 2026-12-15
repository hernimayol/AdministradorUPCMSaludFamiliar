import { Routes } from '@angular/router';

import { conRol, conSesion, sinSesion } from './core/auth/auth.guards';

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
    loadComponent: () => import('./layout/layout').then((m) => m.Layout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Inicio | ISSUNNE',
        loadComponent: () => import('./features/inicio/inicio').then((m) => m.Inicio),
      },
      {
        path: 'pacientes',
        title: 'Pacientes | ISSUNNE',
        canActivate: [conRol('SALUD_FAMILIAR', 'UPCM')],
        data: { titulo: 'Pacientes' },
        loadComponent: () =>
          import('./features/en-construccion/en-construccion').then((m) => m.EnConstruccion),
      },
      {
        path: 'usuarios',
        title: 'Usuarios | ISSUNNE',
        canActivate: [conRol('ADMINISTRADOR')],
        data: { titulo: 'Usuarios' },
        loadComponent: () =>
          import('./features/en-construccion/en-construccion').then((m) => m.EnConstruccion),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
