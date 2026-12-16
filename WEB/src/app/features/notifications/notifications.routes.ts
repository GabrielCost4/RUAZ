import { Routes } from '@angular/router';

export const NOTIFICATIONS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/notifications-list/notifications-list.page').then(
        (m) => m.NotificationsListPage
      ),
  },
];
