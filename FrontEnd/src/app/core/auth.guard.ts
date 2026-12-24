import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStateService } from './auth-state.service';

export const authGuard: CanActivateFn = () => {
  const state = inject(AuthStateService);
  const router = inject(Router);
  return state.token() ? true : router.createUrlTree(['/login']);
};

export const guestGuard: CanActivateFn = () => {
  const state = inject(AuthStateService);
  const router = inject(Router);
  return state.token() ? router.createUrlTree(['/home']) : true;
};
