import { Routes } from '@angular/router';
const panel = () => import('./admin-panel.component').then((m) => m.AdminPanelComponent);
export const ADMIN_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'admin.overview',
    loadComponent: panel,
    data: { section: 'overview' },
  },
  {
    path: 'dealerships',
    title: 'admin.dealerships',
    loadComponent: panel,
    data: { section: 'dealerships' },
  },
  {
    path: 'dealerships/:id',
    title: 'admin.dealershipDetails',
    loadComponent: panel,
    data: { section: 'details' },
  },
  { path: 'users', title: 'admin.users', loadComponent: panel, data: { section: 'users' } },
  { path: 'audit', title: 'admin.audit', loadComponent: panel, data: { section: 'audit' } },
  {
    path: 'settings',
    title: 'nav.settings',
    loadComponent: () => import('../settings/settings.component').then((m) => m.SettingsComponent),
  },
  { path: '**', redirectTo: '' },
];
