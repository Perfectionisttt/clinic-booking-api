import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ClinicApiService } from '../core/clinic-api.service';
import { ToastService } from '../core/toast.service';
import { apiErrorMessage } from '../core/interceptors';
import { Patient } from '../core/models';

@Component({
  selector: 'app-profile',
  imports: [ReactiveFormsModule],
  template: `
    <div class="container">
      <h1 class="page-title">My Profile</h1>
      <p class="page-sub">Keep your details up to date for your visits.</p>
      @if (loading()) { <div class="spinner"></div> }
      @else if (patient(); as p) {
        <section class="card wrap">
          <div class="head">
            <div class="avatar">{{ initials(p.fullName) }}</div>
            <div><h2>{{ p.fullName }}</h2><p>{{ p.email }}</p></div>
          </div>
          <form [formGroup]="form" (ngSubmit)="save()">
            <label for="dob">Date of birth</label>
            <input id="dob" type="date" formControlName="dateOfBirth">
            <label for="phone">Phone number</label>
            <input id="phone" type="tel" formControlName="phoneNumber" placeholder="+20 1xx xxx xxxx">
            <label for="blood">Blood type</label>
            <select id="blood" formControlName="bloodType">
              <option value="">Not specified</option>
              @for (t of bloodTypes; track t) { <option [value]="t">{{ t }}</option> }
            </select>
            @if (error()) { <div class="form-error">{{ error() }}</div> }
            <button class="btn" type="submit" [disabled]="form.invalid || busy()">
              {{ busy() ? 'Saving…' : 'Save changes' }}
            </button>
          </form>
        </section>
      }
    </div>`,
  styles: [`
    .wrap { max-width: 560px; padding: 32px; }
    .head { display: flex; gap: 18px; align-items: center; margin-bottom: 10px; }
    .avatar { width: 70px; height: 70px; border-radius: 50%; background: var(--teal-light); color: var(--teal-dark);
      display: grid; place-items: center; font-size: 25px; font-weight: 800; }
    h2 { margin: 0; }
    .head p { margin: 4px 0 0; color: var(--muted); }
    .btn { margin-top: 24px; }
  `]
})
export class Profile implements OnInit {
  private api = inject(ClinicApiService);
  private fb = inject(FormBuilder);
  private toast = inject(ToastService);
  readonly patient = signal<Patient | null>(null);
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly bloodTypes = ['A+', 'A-', 'B+', 'B-', 'AB+', 'AB-', 'O+', 'O-'];
  readonly form = this.fb.nonNullable.group({
    dateOfBirth: [''],
    phoneNumber: ['', Validators.maxLength(30)],
    bloodType: ['']
  });

  ngOnInit(): void {
    this.api.getMyProfile().subscribe({
      next: p => {
        this.patient.set(p);
        this.form.patchValue({
          dateOfBirth: p.dateOfBirth ?? '',
          phoneNumber: p.phoneNumber ?? '',
          bloodType: p.bloodType ?? ''
        });
        this.loading.set(false);
      },
      error: err => { this.loading.set(false); this.error.set(apiErrorMessage(err)); }
    });
  }

  save(): void {
    this.busy.set(true);
    this.error.set('');
    const v = this.form.getRawValue();
    this.api.updateMyProfile({
      dateOfBirth: v.dateOfBirth || null,
      phoneNumber: v.phoneNumber || null,
      bloodType: v.bloodType || null
    }).subscribe({
      next: p => { this.patient.set(p); this.busy.set(false); this.toast.success('Profile updated.'); },
      error: err => { this.busy.set(false); this.error.set(apiErrorMessage(err)); }
    });
  }

  initials(name: string): string {
    return name.split(' ').map(p => p[0]).slice(0, 2).join('').toUpperCase();
  }
}
