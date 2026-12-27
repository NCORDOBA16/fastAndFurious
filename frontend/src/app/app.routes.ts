import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth-guard';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/login/login/login').then((m) => m.Login),
  },
  {
    path: 'usuario-bloqueado',
    loadComponent: () =>
      import('./features/usuario-bloqueado/usuario-bloqueado/usuario-bloqueado').then((m) => m.UsuarioBloqueado),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./shared/layout/shell/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'admision' },
      {
        path: 'admision',
        loadComponent: () => import('./features/admision/admision/admision').then((m) => m.Admision),
      },
      {
        path: 'reporte',
        loadComponent: () => import('./features/reporte/reporte/reporte').then((m) => m.Reporte),
      },
      {
        path: 'documentos/:tipo/:id',
        loadComponent: () =>
          import('./features/documentos/documento-impresion/documento-impresion').then((m) => m.DocumentoImpresion),
      },
    ],
  },
  { path: '**', redirectTo: 'admision' },
];
