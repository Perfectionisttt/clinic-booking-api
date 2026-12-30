import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ClinicApiService } from '../core/clinic-api.service';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { apiErrorMessage } from '../core/interceptors';
import { Doctor, DoctorDaySchedule, doctorDisplayName } from '../core/models';

interface Slot { label: string; startAtUtc: string; duration: number; booked: boolean; past: boolean; }

/**
 * Doctor profile + booking. Available slots are derived from the doctor's
 * working windows for the chosen day minus already-booked slots.
 * Note: schedule times are UTC (as stored by the API); slots are labelled in UTC.
 */
@Component({
  selector: 'app-doctor-details',
  imports: [FormsModule],
  template: `
    <div class="container">
      @if (loading()) { <div class="spinner"></div> }
      @else if (doctor(); as doc) {
        <div class="layout">
          <section class="card profile">
            <div class="avatar">{{ initials(doc.fullName) }}</div>
            <h1>Dr. {{ displayName(doc.fullName) }}</h1>
            <p class="spec">{{ doc.specializationName }}</p>
            <p class="bio">{{ doc.bio ?? 'Experienced specialist providing careful diagnosis and follow-up care.' }}</p>
            <div class="facts">
              <div><strong>{{ doc.yearsOfExperience }}</strong><span>Years experience</span></div>
              <div><strong>{{ doc.consultationFee }} EGP</strong><span>Consultation fee</span></div>
            </div>
          </section>

          <section class="card booking">
            <h2>Book an Appointment</h2>
            <label for="date">Choose a date</label>
            <input id="date" type="date" [(ngModel)]="date" [min]="today" (ngModelChange)="loadSchedule()">
            <p class="hint">Times are shown in UTC, matching the clinic schedule.</p>

            @if (scheduleLoading()) { <div class="spinner small-spin"></div> }
            @else if (slots().length === 0) {
              <div class="empty">The doctor is not working on this day. Please pick another date.</div>
            } @else {
              <div class="slots">
                @for (slot of slots(); track slot.startAtUtc) {
                  <button type="button" class="slot" [class.selected]="selected() === slot"
                    [disabled]="slot.booked || slot.past" (click)="selected.set(slot)">
                    {{ slot.label }}@if (slot.booked) { <small>Booked</small> }
                  </button>
                }
              </div>
              <label for="reason">Reason for visit (optional)</label>
              <input id="reason" type="text" placeholder="e.g. Regular check-up" [(ngModel)]="reason">
              @if (error()) { <div class="form-error">{{ error() }}</div> }
              <button class="btn book" [disabled]="!selected() || booking()" (click)="book()">
                {{ booking() ? 'Booking…' : (auth.isLoggedIn() ? 'Confirm Booking' : 'Log in to Book') }}
              </button>
            }
          </section>
        </div>
      } @else {
        <div class="empty">Doctor not found.</div>
      }
    </div>`,
  styles: [`
    .layout { display: grid; grid-template-columns: 380px 1fr; gap: 24px; margin-top: 36px; align-items: start; }
    .profile { padding: 34px 28px; text-align: center; }
    .avatar { width: 92px; height: 92px; margin: 0 auto 14px; border-radius: 50%; background: var(--teal-light);
      color: var(--teal-dark); display: grid; place-items: center; font-size: 33px; font-weight: 800; }
    h1 { margin: 0; font-size: 26px; }
    .spec { color: var(--teal); font-weight: 700; margin: 6px 0 14px; }
    .bio { color: var(--muted); line-height: 1.65; }
    .facts { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; margin-top: 22px; }
    .facts div { background: var(--bg); border-radius: 12px; padding: 16px 8px; }
    .facts strong { display: block; font-size: 19px; }
    .facts span { color: var(--muted); font-size: 13px; }
    .booking { padding: 30px; }
    .booking h2 { margin-top: 0; }
    .hint { color: var(--muted); font-size: 13px; margin: 8px 0 0; }
    .slots { display: grid; grid-template-columns: repeat(auto-fill, minmax(104px, 1fr)); gap: 10px; margin: 20px 0 6px; }
    .slot { padding: 12px 6px; border-radius: 10px; border: 1.5px solid var(--border); background: #fff;
      font-weight: 700; cursor: pointer; font-size: 14.5px; color: var(--ink); }
    .slot small { display: block; font-weight: 600; color: var(--danger); font-size: 11.5px; }
    .slot:hover:not(:disabled) { border-color: var(--teal); }
    .slot.selected { background: var(--teal); color: #fff; border-color: var(--teal); }
    .slot:disabled { opacity: .45; cursor: not-allowed; }
    .book { width: 100%; justify-content: center; margin-top: 20px; padding: 14px; font-size: 16px; }
    .small-spin { margin: 30px auto; }
    @media (max-width: 860px) { .layout { grid-template-columns: 1fr; } }
  `]
})
export class DoctorDetails implements OnInit {
  private api = inject(ClinicApiService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private toast = inject(ToastService);
  readonly auth = inject(AuthService);

  readonly doctor = signal<Doctor | null>(null);
  readonly schedule = signal<DoctorDaySchedule | null>(null);
  readonly loading = signal(true);
  readonly scheduleLoading = signal(false);
  readonly booking = signal(false);
  readonly error = signal('');
  readonly selected = signal<Slot | null>(null);
  date = new Date().toISOString().slice(0, 10);
  readonly today = this.date;
  reason = '';

  /** Expand working windows into slots and mark booked/past ones. */
  readonly slots = computed<Slot[]>(() => {
    const day = this.schedule();
    if (!day) return [];
    const booked = new Set(day.bookedSlots
      .filter(b => b.status !== 'Cancelled')
      .map(b => new Date(b.startAtUtc).getTime()));
    const result: Slot[] = [];
    for (const window of day.workingWindows) {
      const [sh, sm] = window.startTime.split(':').map(Number);
      const [eh, em] = window.endTime.split(':').map(Number);
      let cursor = sh * 60 + sm;
      const end = eh * 60 + em;
      while (cursor + window.slotDurationMinutes <= end) {
        const hh = String(Math.floor(cursor / 60)).padStart(2, '0');
        const mm = String(cursor % 60).padStart(2, '0');
        const startAtUtc = `${this.date}T${hh}:${mm}:00Z`;
        result.push({
          label: `${hh}:${mm}`, startAtUtc, duration: window.slotDurationMinutes,
          booked: booked.has(new Date(startAtUtc).getTime()),
          past: new Date(startAtUtc).getTime() <= Date.now()
        });
        cursor += window.slotDurationMinutes;
      }
    }
    return result;
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.api.getDoctor(id).subscribe({
      next: doc => { this.doctor.set(doc); this.loading.set(false); this.loadSchedule(); },
      error: () => this.loading.set(false)
    });
  }

  loadSchedule(): void {
    const doc = this.doctor();
    if (!doc) return;
    this.scheduleLoading.set(true);
    this.selected.set(null);
    this.api.getDoctorDaySchedule(doc.id, this.date).subscribe({
      next: day => { this.schedule.set(day); this.scheduleLoading.set(false); },
      error: () => this.scheduleLoading.set(false)
    });
  }

  book(): void {
    const doc = this.doctor();
    const slot = this.selected();
    if (!doc || !slot) return;
    if (!this.auth.isLoggedIn()) {
      void this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
      return;
    }
    if (!this.auth.hasRole('Patient')) {
      this.error.set('Only patient accounts can book appointments.');
      return;
    }
    this.booking.set(true);
    this.error.set('');
    this.api.bookAppointment(doc.id, slot.startAtUtc, slot.duration, this.reason || null).subscribe({
      next: () => {
        this.booking.set(false);
        this.toast.success(`Appointment booked with Dr. ${doc.fullName} on ${this.date} at ${slot.label} UTC.`);
        void this.router.navigate(['/my-appointments']);
      },
      error: err => { this.booking.set(false); this.error.set(apiErrorMessage(err)); this.loadSchedule(); }
    });
  }

  initials(name: string): string {
    return name.split(' ').map(p => p[0]).slice(0, 2).join('').toUpperCase();
  }
  readonly displayName = doctorDisplayName;
}
