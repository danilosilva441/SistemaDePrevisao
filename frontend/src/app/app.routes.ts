import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth.guards';
import { ShellComponent } from './layout/shell.component';
import { licencaGuard } from './core/licenca/licenca.guard';

export const routes: Routes = [
  {
    path: 'ativacao',
    loadComponent: () =>
      import('./features/ativacao/ativacao.component').then((m) => m.AtivacaoComponent)
  },
  {
    path: 'login',
    canActivate: [licencaGuard, guestGuard],
    loadComponent: () =>
      import('./features/identidade/login.component').then((m) => m.LoginComponent)
  },
  {
    path: 'registro',
    canActivate: [licencaGuard, guestGuard],
    loadComponent: () =>
      import('./features/identidade/registro.component').then((m) => m.RegistroComponent)
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [licencaGuard, authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent)
      },
      {
        path: 'unidades/:id',
        loadComponent: () =>
          import('./features/unidades/unidade-detalhes.component').then((m) => m.UnidadeDetalhesComponent)
      },
      {
        path: 'unidades/:id/escalas',
        loadComponent: () =>
          import('./features/escalas/unidade-escalas.component').then((m) => m.UnidadeEscalasComponent)
      },

      {
        path: 'unidades/:id/vagas',
        loadComponent: () =>
          import('./features/vagas/unidade-vagas.component').then((m) => m.UnidadeVagasComponent)
      },

    ]
  },
  {
    path: '**',
    loadComponent: () =>
      import('./shared/pages/nao-encontrado.component').then((m) => m.NaoEncontradoComponent)
  }
];
