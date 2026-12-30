import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ClinicApiService } from '../core/clinic-api.service';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { apiErrorMessage } from '../core/interceptors';
import { Appointment, doctorDisplayName } from '../core/models';

@Component({
  selector: 'app-my-appointments',
  imports: [DatePipe, FormsModule, RouterLink],
  template: `
    <div class="container">
      <h1 class="page-title">My Appointments</h1>
      <p class="page-sub">Your upcoming and past visits.</p>

      @if (loading()) { <div class="spinner"></div> }
      @else if (appointments().length === 0) {
        <div class="empty">You have no appointments yet.<br><br>
          <a routerLink="/doctors" class="btn">Find a Doctor</a></div>
      } @else {
        <h2>Upcoming</h2>
        @if (upcoming().length === 0) { <p class="none">No upcoming appointments.</p> }
        @for (appt of upcoming(); track appt.id) {
          <article class="card row">
            <div class="info">
              <h3>Dr. {{ displayName(appt.doctorName) }} <span class="badge {{ appt.status }}">{{ appt.status }}</span></h3>
              <p>{{ appt.specializationName }} · {{ appt.startAtUtc | date: 'EEE, d MMM y, h:mm a' : 'UTC' }} UTC · {{ appt.durationMinutes }} min</p>
              @if (appt.reason) { <p class="reason">“{{ appt.reason }}”</p> }
            </div>
            <div class="actions">
              @if (reschedulingId() === appt.id) {
                <input type="datetime-local" [(ngModel)]="newTime">
                <button class="btn small" (click)="reschedule(appt)">Save</button>
                <button class="btn ghost small" (click)="reschedulingId.set(null)">Back</button>
              } @else {
                <button class="btn ghost small" (click)="startReschedule(appt)">Reschedule</button>
                <button class="btn danger small" (click)="cancel(appt)">Cancel</button>
              }
            </div>
          </article>
        }

        <h2>Past &amp; Cancelled</h2>
        @if (past().length === 0) { <p class="none">Nothing here yet.</p> }
        @for (appt of past(); track appt.id) {
          <article class="card row dim">
            <div class="info">
              <h3>Dr. {{ displayName(appt.doctorName) }} <span class="badge {{ appt.status }}">{{ appt.status }}</span></h3>
              <p>{{ appt.specializationName }} · {{ appt.startAtUtc | date: 'EEE, d MMM y, h:mm a' : 'UTC' }} UTC</p>
            </div>
          </article>
        }
      }
    </div>`,
  styles: [`
    h2 { margin: 30px 0 16px; font-size: 21px; }
    .row { display: flex; justify-content: space-between; align-items: center; gap: 18px; padding: 20px 24px; margin-bottom: 14px; flex-wrap: wrap; }
    .row.dim { opacity: .72; }
    h3 { margin: 0 0 6px; font-size: 18px; display: flex; gap: 10px; align-items: center; }
    p { margin: 0; color: var(--muted); }
    .reason { margin-top: 5px; font-style: italic; }
    .actions { display: flex; gap: 10px; align-items: center; flex-wrap: wrap; }
    .actions input { width: auto; }
    .none { color: var(--muted); }
  `]
})
export class MyAppointments implements OnInit {
  private api = inject(ClinicApiService);
  private toast = inject(ToastService);
  readonly auth = inject(AuthService);
  readonly appointments = signal<Appointment[]>([]);
  readonly loading = signal(true);
  readonly reschedulingId = signal<string | null>(null);
  newTime = '';

  readonly upcoming = computed(() => this.appointments()
    .filter(a => (a.status === 'Pending' || a.status === 'Confirmed')
      && new Date(a.startAtUtc).getTime() > Date.now())
    .sort((a, b) => a.startAtUtc.localeCompare(b.startAtUtc)));
  readonly past = computed(() => this.appointments()
    .filter(a => !this.upcoming().includes(a))
    .sort((a, b) => b.startAtUtc.localeCompare(a.startAtUtc)));

  ngOnInit(): void { this.load(); }

  load(): void {
    this.loading.set(true);
    this.api.getMyAppointments().subscribe({
      next: page => { this.appointments.set(page.items); this.loading.set(false); },
      error: err => { this.loading.set(false); this.toast.error(apiErrorMessage(err)); }
    });
  }

  cancel(appt: Appointment): void {
    if (!confirm(`Cancel your appointment with Dr. ${appt.doctorName}?`)) return;
    this.api.cancelAppointment(appt.id).subscribe({
      next: () => { this.toast.success('Appointment cancelled.'); this.load(); },
      error: err => this.toast.error(apiErrorMessage(err))
    });
  }

  startReschedule(appt: Appointment): void {
    this.reschedulingId.set(appt.id);
    this.newTime = appt.startAtUtc.slice(0, 16);
  }

  reschedule(appt: Appointment): void {
    if (!this.newTime) return;
    // datetime-local has no timezone; the API works in UTC, so treat the value as UTC.
    const newStartAtUtc = `${this.newTime}:00Z`;
    this.api.rescheduleAppointment(appt.id, newStartAtUtc).subscribe({
      next: () => { this.toast.success('Appointment rescheduled.'); this.reschedulingId.set(null); this.load(); },
      error: err => this.toast.error(apiErrorMessage(err))
    });
  }
  readonly displayName = doctorDisplayName;
}
