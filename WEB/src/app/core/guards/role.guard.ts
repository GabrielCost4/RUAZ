import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../stores/session.store';

export const roleGuard = (allowedRoles: string[]): CanActivateFn => {
  return () => {
    const sessionStore = inject(SessionStore);
    const router = inject(Router);

    if (sessionStore.hasRole(allowedRoles)) {
      return true;
    }

    return router.createUrlTree(['/products']);
  };
};
