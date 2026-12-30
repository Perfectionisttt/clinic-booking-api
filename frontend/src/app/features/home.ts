import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClinicApiService } from '../core/clinic-api.service';
import { Doctor, Specialization } from '../core/models';
import { DoctorCard } from '../shared/doctor-card';

const ICONS: Record<string, string> = {
  Cardiology: '❤️', Dermatology: '🧴', Pediatrics: '🧸', Orthopedics: '🦴',
  Neurology: '🧠', Dentistry: '🦷', Ophthalmology: '👁️', 'Internal Medicine': '🩺'
};

@Component({
  selector: 'app-home',
  imports: [RouterLink, DoctorCard],
  template: `
    <section class="hero">
      <div class="container">
        <h1>Your health, <span>booked in minutes.</span></h1>
        <p>Find trusted doctors by specialization, see their real availability,
           and reserve your appointment online — no phone calls, no waiting.</p>
        <div class="cta">
          <a routerLink="/doctors" class="btn big">Find a Doctor</a>
          <a routerLink="/register" class="btn ghost big">Create Free Account</a>
        </div>
        <div class="stats">
          <div><strong>{{ doctors().length }}+</strong><span>Doctors</span></div>
          <div><strong>{{ specializations().length }}</strong><span>Specializations</span></div>
          <div><strong>24/7</strong><span>Online booking</span></div>
        </div>
      </div>
    </section>

    <section class="container section">
      <h2>Browse by Specialization</h2>
      @if (loading()) { <div class="spinner"></div> }
      <div class="grid specs">
        @for (spec of specializations(); track spec.id) {
          <a class="card spec" [routerLink]="['/doctors']" [queryParams]="{ specializationId: spec.id }">
            <div class="icon">{{ icon(spec.name) }}</div>
            <h3>{{ spec.name }}</h3>
            <p>{{ spec.description ?? 'Expert care and follow-up.' }}</p>
            <span>{{ spec.doctorsCount }} doctor(s)</span>
          </a>
        }
      </div>
    </section>

    <section class="container section">
      <h2>Featured Doctors</h2>
      <div class="grid docs">
        @for (doctor of doctors(); track doctor.id) { <app-doctor-card [doctor]="doctor" /> }
      </div>
    </section>

    <section class="container section">
      <h2>How It Works</h2>
      <div class="grid steps">
        <div class="card step"><div class="num">1</div><h3>Create your account</h3><p>Register in under a minute with your email.</p></div>
        <div class="card step"><div class="num">2</div><h3>Pick a doctor &amp; time</h3><p>Browse specializations and choose an available slot that suits you.</p></div>
        <div class="card step"><div class="num">3</div><h3>Get confirmed</h3><p>The clinic confirms your visit; manage or reschedule anytime.</p></div>
      </div>
    </section>`,
  styles: [`
    .hero { background: linear-gradient(135deg, #0a5e5d, #0e7c7b 55%, #35b5b3); color: #fff; padding: 78px 0 64px; text-align: center; }
    .hero h1 { font-size: 46px; margin: 0 0 16px; }
    .hero h1 span { color: #bff0ee; }
    .hero p { font-size: 18px; max-width: 640px; margin: 0 auto 30px; line-height: 1.65; color: #e2f4f3; }
    .cta { display: flex; gap: 14px; justify-content: center; flex-wrap: wrap; }
    .btn.big { padding: 14px 30px; font-size: 16.5px; background: #fff; color: var(--teal-dark); }
    .btn.ghost.big { background: transparent; color: #fff; border-color: #fff; }
    .stats { display: flex; gap: 54px; justify-content: center; margin-top: 46px; }
    .stats strong { display: block; font-size: 27px; }
    .stats span { color: #cdecea; font-size: 14px; }
    .section { padding-top: 52px; }
    .section h2 { font-size: 27px; margin: 0 0 24px; text-align: center; }
    .grid { display: grid; gap: 20px; }
    .specs { grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); }
    .docs { grid-template-columns: repeat(auto-fill, minmax(250px, 1fr)); }
    .steps { grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); }
    .spec { padding: 24px; color: var(--ink); transition: transform .15s; }
    .spec:hover { transform: translateY(-4px); text-decoration: none; }
    .spec .icon { font-size: 34px; }
    .spec h3 { margin: 10px 0 6px; }
    .spec p { color: var(--muted); margin: 0 0 10px; line-height: 1.55; font-size: 14.5px; }
    .spec span { color: var(--teal); font-weight: 700; font-size: 13.5px; }
    .step { padding: 28px 24px; text-align: center; }
    .step .num { width: 46px; height: 46px; margin: 0 auto 12px; border-radius: 50%;
      background: var(--teal); color: #fff; display: grid; place-items: center; font-weight: 800; font-size: 19px; }
    .step p { color: var(--muted); line-height: 1.6; }
    @media (max-width: 640px) { .hero h1 { font-size: 33px; } .stats { gap: 30px; } }
  `]
})
export class Home implements OnInit {
  private api = inject(ClinicApiService);
  readonly specializations = signal<Specialization[]>([]);
  readonly doctors = signal<Doctor[]>([]);
  readonly loading = signal(true);

  ngOnInit(): void {
    this.api.getSpecializations().subscribe({
      next: specs => { this.specializations.set(specs); this.loading.set(false); },
      error: () => this.loading.set(false)
    });
    this.api.getDoctors({ sortBy: 'experience', sortDescending: true, pageSize: 4 })
      .subscribe({ next: page => this.doctors.set(page.items), error: () => undefined });
  }
  icon(name: string): string { return ICONS[name] ?? '🩺'; }
}
