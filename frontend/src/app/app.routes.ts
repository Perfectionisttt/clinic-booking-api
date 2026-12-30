import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards';

/** Lazy-loaded routes: each page's code downloads only when visited. */
export const routes: Routes = [
  { path: '', loadComponent: () => import('./features/home').then(m => m.Home), title: 'ClinicBooking — Book a Doctor' },
  { path: 'doctors', loadComponent: () => import('./features/doctors').then(m => m.Doctors), title: 'Doctors — ClinicBooking' },
  { path: 'doctors/:id', loadComponent: () => import('./features/doctor-details').then(m => m.DoctorDetails), title: 'Doctor — ClinicBooking' },
  { path: 'login', loadComponent: () => import('./features/auth-pages').then(m => m.Login), title: 'Log in — ClinicBooking' },
  { path: 'register', loadComponent: () => import('./features/auth-pages').then(m => m.Register), title: 'Register — ClinicBooking' },
  { path: 'my-appointments', canActivate: [authGuard], loadComponent: () => import('./features/my-appointments').then(m => m.MyAppointments), title: 'My Appointments — ClinicBooking' },
  { path: 'profile', canActivate: [roleGuard('Patient')], loadComponent: () => import('./features/profile').then(m => m.Profile), title: 'My Profile — ClinicBooking' },
  { path: 'manage', canActivate: [roleGuard('Doctor', 'Admin')], loadComponent: () => import('./features/manage').then(m => m.Manage), title: 'Manage — ClinicBooking' },
  { path: 'admin', canActivate: [roleGuard('Admin')], loadComponent: () => import('./features/admin').then(m => m.Admin), title: 'Admin — ClinicBooking' },
  { path: '**', loadComponent: () => import('./features/not-found').then(m => m.NotFound), title: 'Not Found — ClinicBooking' }
];
