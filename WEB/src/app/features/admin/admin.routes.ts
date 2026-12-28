import { Routes } from '@angular/router';

export const ADMIN_ROUTES: Routes = [
  {
    path: 'reports',
    loadComponent: () =>
      import('./pages/reports-moderation/reports-moderation.page').then(
        (m) => m.ReportsModerationPage
      ),
  },
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'reports',
  },
];
