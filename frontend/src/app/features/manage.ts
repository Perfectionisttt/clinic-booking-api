import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ClinicApiService } from '../core/clinic-api.service';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { apiErrorMessage } from '../core/interceptors';
import { Appointment, doctorDisplayName } from '../core/models';

/**
 * Doctor/Admin appointment management. The API's /appointments/my returns
 * the doctor's own appointments (all of them for admins), so this page is
 * fully backed by real endpoints.
 */
@Component({
  selector: 'app-manage',
  imports: [DatePipe, FormsModule],
  template: `
    <div class="container">
      <h1 class="page-title">{{ auth.hasRole('Admin') ? 'All Appointments' : 'My Schedule' }}</h1>
      <p class="page-sub">Confirm, complete, or mark visits as no-show.</p>

      <div class="filters">
        <select [(ngModel)]="status" (ngModelChange)="load()">
          <option value="">All statuses</option>
          <option>Pending</option><option>Confirmed</option><option>Completed</option>
          <option>Cancelled</option><option>NoShow</option>
        </select>
      </div>

      @if (loading()) { <div class="spinner"></div> }
      @else if (appointments().length === 0) { <div class="empty">No appointments found.</div> }
      @else {
        @for (appt of appointments(); track appt.id) {
          <article class="card row">
            <div>
              <h3>{{ appt.patientName }} <span class="badge {{ appt.status }}">{{ appt.status }}</span></h3>
              <p>with Dr. {{ displayName(appt.doctorName) }} ({{ appt.specializationName }}) ·
                 {{ appt.startAtUtc | date: 'EEE, d MMM y, h:mm a' : 'UTC' }} UTC · {{ appt.durationMinutes }} min</p>
              @if (appt.reason) { <p class="reason">“{{ appt.reason }}”</p> }
            </div>
            <div class="actions">
              @if (appt.status === 'Pending') {
                <button class="btn small" (click)="act(appt, 'confirm')">Confirm</button>
              }
              @if (appt.status === 'Pending' || appt.status === 'Confirmed') {
                <button class="btn ghost small" (click)="act(appt, 'complete')">Complete</button>
                <button class="btn ghost small" (click)="act(appt, 'noShow')">No-show</button>
                <button class="btn danger small" (click)="act(appt, 'cancel')">Cancel</button>
              }
            </div>
          </article>
        }
      }
    </div>`,
  styles: [`
    .filters { max-width: 280px; margin-bottom: 24px; }
    .row { display: flex; justify-content: space-between; align-items: center; gap: 18px; padding: 20px 24px; margin-bottom: 14px; flex-wrap: wrap; }
    h3 { margin: 0 0 6px; font-size: 18px; display: flex; gap: 10px; align-items: center; }
    p { margin: 0; color: var(--muted); }
    .reason { margin-top: 5px; font-style: italic; }
    .actions { display: flex; gap: 10px; flex-wrap: wrap; }
  `]
})
export class Manage implements OnInit {
  private api = inject(ClinicApiService);
  private toast = inject(ToastService);
  readonly auth = inject(AuthService);
  readonly appointments = signal<Appointment[]>([]);
  readonly loading = signal(true);
  status = '';

  ngOnInit(): void { this.load(); }

  load(): void {
    this.loading.set(true);
    this.api.getMyAppointments(this.status || undefined).subscribe({
      next: page => {
        this.appointments.set([...page.items].sort((a, b) => a.startAtUtc.localeCompare(b.startAtUtc)));
        this.loading.set(false);
      },
      error: err => { this.loading.set(false); this.toast.error(apiErrorMessage(err)); }
    });
  }

  act(appt: Appointment, action: 'confirm' | 'complete' | 'noShow' | 'cancel'): void {
    const call = {
      confirm: () => this.api.confirmAppointment(appt.id),
      complete: () => this.api.completeAppointment(appt.id),
      noShow: () => this.api.noShowAppointment(appt.id),
      cancel: () => this.api.cancelAppointment(appt.id)
    }[action];
    call().subscribe({
      next: () => { this.toast.success('Appointment updated.'); this.load(); },
      error: err => this.toast.error(apiErrorMessage(err))
    });
  }
  readonly displayName = doctorDisplayName;
}
