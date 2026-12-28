import { Routes } from '@angular/router';

import { conClavePropia, conRol, conSesion, sinSesion } from './core/auth/auth.guards';
import { NOMBRES_PROGRAMA, PROGRAMAS, RUTA_PROGRAMA } from './features/pacientes/pacientes.models';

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
          { path: '', pathMatch: 'full', redirectTo: 'upcm' },
          ...PROGRAMAS.map((programa) => ({
            path: RUTA_PROGRAMA[programa],
            // Llega a cada pantalla como input: "programa".
            data: { programa },
            children: [
              {
                path: '',
                pathMatch: 'full' as const,
                title: `Pacientes de ${NOMBRES_PROGRAMA[programa]} | ISSUNNE`,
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
                path: ':id/unir',
                title: 'Unir fichas | ISSUNNE',
                loadComponent: () =>
                  import('./features/pacientes/unir-pacientes').then((m) => m.UnirPacientes),
              },
              {
                path: ':id',
                title: 'Paciente | ISSUNNE',
                loadComponent: () =>
                  import('./features/pacientes/detalle-paciente').then((m) => m.DetallePaciente),
              },
            ],
          })),
          {
            // Sin programa: los enlaces de la auditoría y de la importación.
            path: ':id',
            title: 'Paciente | ISSUNNE',
            loadComponent: () =>
              import('./features/pacientes/detalle-paciente').then((m) => m.DetallePaciente),
          },
        ],
      },
      {
        path: 'graficos',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'upcm' },
          ...PROGRAMAS.map((programa) => ({
            path: RUTA_PROGRAMA[programa],
            data: { programa },
            title: `Gráficos de ${NOMBRES_PROGRAMA[programa]} | ISSUNNE`,
            loadComponent: () => import('./features/graficos/graficos').then((m) => m.Graficos),
          })),
        ],
      },
      {
        path: 'mensajes',
        title: 'Mensajes | ISSUNNE',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        loadComponent: () => import('./features/mensajes/mensajes').then((m) => m.MensajesPantalla),
      },
      {
        path: 'turnos',
        title: 'Turnos | ISSUNNE',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        loadComponent: () => import('./features/turnos/turnos').then((m) => m.TurnosPantalla),
      },
      {
        path: 'hba1c',
        title: 'HbA1c para repetir | ISSUNNE',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        loadComponent: () =>
          import('./features/hba1c/hba1c-pendientes').then((m) => m.HbA1cPendientes),
      },
      {
        path: 'metas',
        title: 'Metas | ISSUNNE',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        loadComponent: () => import('./features/metas/metas').then((m) => m.Metas),
      },
      {
        path: 'tipos-gasto',
        title: 'Estudios y atenciones | ISSUNNE',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        loadComponent: () => import('./features/tipos-gasto/tipos-gasto').then((m) => m.TiposGasto),
      },
      {
        path: 'planillas',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        children: [
          {
            path: '',
            pathMatch: 'full',
            title: 'Importar y exportar | ISSUNNE',
            loadComponent: () => import('./features/planillas/planillas').then((m) => m.Planillas),
          },
          {
            path: ':id',
            title: 'Revisar importación | ISSUNNE',
            loadComponent: () =>
              import('./features/planillas/revisar-importacion').then((m) => m.RevisarImportacion),
          },
        ],
      },
      {
        path: 'auditoria',
        title: 'Auditoría | ISSUNNE',
        canActivate: [conRol('ADMINISTRADOR', 'CORRIENTES', 'CHACO')],
        loadComponent: () => import('./features/auditoria/auditoria').then((m) => m.Auditoria),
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
