import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../core/services/auth.service';
export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService); const router = inject(Router);
  return auth.initialize().pipe(map(ready => !ready ? false : auth.isAuthenticated() ? true : router.parseUrl('/login')));
};
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService); const router = inject(Router);
  return auth.initialize().pipe(map(ready => !ready ? false : auth.isAuthenticated() && auth.homeUrl() !== '/login' ? router.parseUrl(auth.homeUrl()) : true));
};
export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService); const router = inject(Router);
  return auth.initialize().pipe(map(ready => !ready ? false : auth.isAdmin() ? true : router.parseUrl(auth.homeUrl())));
};
export const ownerGuard: CanActivateFn = () => {
  const auth = inject(AuthService); const router = inject(Router);
  return auth.initialize().pipe(map(ready => !ready ? false : !auth.isAdmin() && auth.canAccessDealership() ? true : router.parseUrl(auth.homeUrl())));
};
