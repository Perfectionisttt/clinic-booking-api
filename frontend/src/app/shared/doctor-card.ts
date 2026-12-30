import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Doctor, doctorDisplayName } from '../core/models';

/** Reusable doctor summary card (home + doctors list). */
@Component({
  selector: 'app-doctor-card',
  imports: [RouterLink],
  template: `
    <article class="card doc">
      <div class="avatar">{{ initials() }}</div>
      <h3>Dr. {{ displayName(doctor().fullName) }}</h3>
      <p class="spec">{{ doctor().specializationName }}</p>
      <p class="meta">⭐ {{ doctor().yearsOfExperience }} years experience</p>
      <p class="meta">Consultation: <strong>{{ doctor().consultationFee }} EGP</strong></p>
      <a class="btn" [routerLink]="['/doctors', doctor().id]">View &amp; Book</a>
    </article>`,
  styles: [`
    .doc { padding: 26px 22px; text-align: center; display: flex; flex-direction: column; align-items: center; gap: 4px; }
    .avatar { width: 72px; height: 72px; border-radius: 50%; background: var(--teal-light); color: var(--teal-dark);
      display: grid; place-items: center; font-size: 26px; font-weight: 800; margin-bottom: 8px; }
    h3 { margin: 0; font-size: 19px; }
    .spec { color: var(--teal); font-weight: 700; margin: 0 0 8px; }
    .meta { color: var(--muted); margin: 2px 0; font-size: 14.5px; }
    .btn { margin-top: 14px; }
  `]
})
export class DoctorCard {
  readonly doctor = input.required<Doctor>();
  initials(): string {
    return this.doctor().fullName.split(' ').map(p => p[0]).slice(0, 2).join('').toUpperCase();
  }
  readonly displayName = doctorDisplayName;
}
