import { Routes } from '@angular/router';
import { AuthShellPage } from './pages/auth-shell/auth-shell.page';

export const AUTH_ROUTES: Routes = [
  {
    path: '',
    component: AuthShellPage,
    children: [
      {
        path: 'login',
        loadComponent: () => import('./pages/login/login.page').then((m) => m.LoginPage),
      },
      {
        path: 'register',
        loadComponent: () => import('./pages/register/register.page').then((m) => m.RegisterPage),
      },
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'login',
      },
    ],
  },
];
