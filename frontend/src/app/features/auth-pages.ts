import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { apiErrorMessage } from '../core/interceptors';

const AUTH_STYLES = `
  .wrap { max-width: 460px; margin: 48px auto; padding: 36px 34px; }
  h1 { margin: 0 0 6px; font-size: 27px; }
  .sub { color: var(--muted); margin: 0 0 10px; }
  .btn { width: 100%; justify-content: center; margin-top: 22px; padding: 13px; font-size: 16px; }
  .switch { text-align: center; color: var(--muted); margin-top: 20px; }
  .demo { background: var(--teal-light); border-radius: 10px; padding: 12px 16px; font-size: 13.5px; margin-top: 18px; line-height: 1.7; }
`;

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="container"><section class="card wrap">
      <h1>Welcome back</h1>
      <p class="sub">Log in to manage your appointments.</p>
      <form [formGroup]="form" (ngSubmit)="submit()">
        <label for="email">Email</label>
        <input id="email" type="email" formControlName="email" placeholder="you@example.com">
        @if (form.controls.email.touched && form.controls.email.invalid) {
          <div class="field-error">Enter a valid email address.</div>
        }
        <label for="password">Password</label>
        <input id="password" type="password" formControlName="password" placeholder="Your password">
        @if (error()) { <div class="form-error">{{ error() }}</div> }
        <button class="btn" type="submit" [disabled]="form.invalid || busy()">
          {{ busy() ? 'Logging in…' : 'Log in' }}
        </button>
      </form>
      <div class="demo">
        <strong>Demo accounts:</strong><br>
        Admin — admin&#64;clinic.local / Admin123!<br>
        Doctor — dr.sara&#64;clinic.local / Doctor123!
      </div>
      <p class="switch">New here? <a routerLink="/register">Create an account</a></p>
    </section></div>`,
  styles: [AUTH_STYLES]
})
export class Login {
  private fb = inject(FormBuilder);
  private auth = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required]
  });

  submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.error.set('');
    const { email, password } = this.form.getRawValue();
    this.auth.login(email, password).subscribe({
      next: () => {
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/my-appointments';
        void this.router.navigateByUrl(returnUrl);
      },
      error: err => { this.busy.set(false); this.error.set(apiErrorMessage(err, 'Login failed. Check your email and password.')); }
    });
  }
}

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="container"><section class="card wrap">
      <h1>Create your account</h1>
      <p class="sub">Register as a patient and book your first appointment.</p>
      <form [formGroup]="form" (ngSubmit)="submit()">
        <label for="fullName">Full name</label>
        <input id="fullName" type="text" formControlName="fullName" placeholder="e.g. Ahmed Samy">
        @if (form.controls.fullName.touched && form.controls.fullName.invalid) {
          <div class="field-error">Please enter your full name.</div>
        }
        <label for="email">Email</label>
        <input id="email" type="email" formControlName="email" placeholder="you@example.com">
        @if (form.controls.email.touched && form.controls.email.invalid) {
          <div class="field-error">Enter a valid email address.</div>
        }
        <label for="password">Password</label>
        <input id="password" type="password" formControlName="password" placeholder="At least 8 characters">
        @if (form.controls.password.touched && form.controls.password.invalid) {
          <div class="field-error">Password needs 8+ characters with upper, lower case and a digit.</div>
        }
        <label for="dob">Date of birth (optional)</label>
        <input id="dob" type="date" formControlName="dateOfBirth">
        <label for="phone">Phone (optional)</label>
        <input id="phone" type="tel" formControlName="phoneNumber" placeholder="+20 1xx xxx xxxx">
        @if (error()) { <div class="form-error">{{ error() }}</div> }
        <button class="btn" type="submit" [disabled]="form.invalid || busy()">
          {{ busy() ? 'Creating account…' : 'Create account' }}
        </button>
      </form>
      <p class="switch">Already registered? <a routerLink="/login">Log in</a></p>
    </section></div>`,
  styles: [AUTH_STYLES]
})
export class Register {
  private fb = inject(FormBuilder);
  private auth = inject(AuthService);
  private router = inject(Router);
  private toast = inject(ToastService);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.maxLength(150)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8),
      Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$/)]],
    dateOfBirth: [''],
    phoneNumber: ['']
  });

  submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.error.set('');
    const v = this.form.getRawValue();
    this.auth.register({
      email: v.email, password: v.password, fullName: v.fullName,
      dateOfBirth: v.dateOfBirth || null, phoneNumber: v.phoneNumber || null
    }).subscribe({
      next: () => { this.toast.success('Welcome to ClinicBooking!'); void this.router.navigate(['/doctors']); },
      error: err => { this.busy.set(false); this.error.set(apiErrorMessage(err, 'Registration failed.')); }
    });
  }
}
