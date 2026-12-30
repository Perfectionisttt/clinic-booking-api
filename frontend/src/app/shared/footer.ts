import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-footer',
  imports: [RouterLink],
  template: `
    <footer>
      <div class="container cols">
        <div>
          <div class="brand">🩺 Clinic<span>Booking</span></div>
          <p>Book appointments with trusted doctors in minutes — no phone calls, no waiting rooms.</p>
        </div>
        <div>
          <h4>Explore</h4>
          <a routerLink="/doctors">Find a doctor</a>
          <a routerLink="/register">Create account</a>
          <a routerLink="/my-appointments">My appointments</a>
        </div>
        <div>
          <h4>Contact</h4>
          <p>12 Tahrir Street, Cairo<br>hello&#64;clinicbooking.example<br>+20 100 000 0000</p>
        </div>
      </div>
      <div class="container copy">© {{ year }} ClinicBooking — built with Angular + .NET 10 Clean Architecture.</div>
    </footer>`,
  styles: [`
    footer { background: var(--ink); color: #cfe0e7; margin-top: 70px; padding: 44px 0 22px; }
    .cols { display: grid; grid-template-columns: 2fr 1fr 1fr; gap: 36px; }
    .brand { font-size: 20px; font-weight: 800; color: #fff; margin-bottom: 10px; }
    .brand span { color: #35b5b3; }
    h4 { color: #fff; margin: 0 0 12px; }
    a { display: block; color: #cfe0e7; margin-bottom: 8px; }
    p { line-height: 1.65; margin: 0; }
    .copy { border-top: 1px solid rgba(255,255,255,.14); margin-top: 30px; padding-top: 16px; font-size: 13.5px; color: #93aeb9; }
    @media (max-width: 760px) { .cols { grid-template-columns: 1fr; } }
  `]
})
export class Footer { readonly year = new Date().getFullYear(); }
