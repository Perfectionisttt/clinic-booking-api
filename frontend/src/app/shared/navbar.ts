import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-navbar',
  imports: [RouterLink, RouterLinkActive],
  template: `
    <header class="nav">
      <div class="container bar">
        <a routerLink="/" class="brand">🩺 Clinic<span>Booking</span></a>
        <nav>
          <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">Home</a>
          <a routerLink="/doctors" routerLinkActive="active">Doctors</a>
          @if (auth.isLoggedIn()) {
            <a routerLink="/my-appointments" routerLinkActive="active">My Appointments</a>
            @if (auth.hasRole('Doctor', 'Admin')) {
              <a routerLink="/manage" routerLinkActive="active">Manage</a>
            }
            @if (auth.hasRole('Admin')) {
              <a routerLink="/admin" routerLinkActive="active">Admin</a>
            }
            @if (auth.hasRole('Patient')) {
              <a routerLink="/profile" routerLinkActive="active">Profile</a>
            }
          }
        </nav>
        <div class="actions">
          @if (auth.user(); as user) {
            <span class="who">{{ user.fullName }} <em>({{ user.role }})</em></span>
            <button class="btn ghost small" (click)="logout()">Log out</button>
          } @else {
            <a routerLink="/login" class="btn ghost small">Log in</a>
            <a routerLink="/register" class="btn small">Register</a>
          }
        </div>
      </div>
    </header>`,
  styles: [`
    .nav { background: #fff; border-bottom: 1px solid var(--border); position: sticky; top: 0; z-index: 50; }
    .bar { display: flex; align-items: center; gap: 28px; height: 66px; }
    .brand { font-size: 21px; font-weight: 800; color: var(--ink); }
    .brand span { color: var(--teal); }
    .brand:hover { text-decoration: none; }
    nav { display: flex; gap: 20px; flex: 1; flex-wrap: wrap; }
    nav a { color: var(--ink); font-weight: 600; font-size: 15px; }
    nav a.active { color: var(--teal); }
    .actions { display: flex; align-items: center; gap: 12px; }
    .who { font-size: 14px; font-weight: 600; }
    .who em { color: var(--muted); font-style: normal; font-weight: 500; }
    @media (max-width: 820px) { .who { display: none; } .bar { gap: 14px; } nav { gap: 12px; } }
  `]
})
export class Navbar {
  readonly auth = inject(AuthService);
  private router = inject(Router);
  logout(): void { this.auth.logout(); void this.router.navigate(['/']); }
}
