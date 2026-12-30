import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ClinicApiService } from '../core/clinic-api.service';
import { ToastService } from '../core/toast.service';
import { apiErrorMessage } from '../core/interceptors';
import { Doctor, Specialization, doctorDisplayName } from '../core/models';

/** Admin panel: specialization CRUD + create doctor + add working schedule. */
@Component({
  selector: 'app-admin',
  imports: [ReactiveFormsModule],
  template: `
    <div class="container">
      <h1 class="page-title">Admin Panel</h1>
      <p class="page-sub">Manage specializations and doctors.</p>

      <div class="layout">
        <section class="card panel">
          <h2>Specializations</h2>
          <form [formGroup]="specForm" (ngSubmit)="saveSpecialization()">
            <label for="specName">Name</label>
            <input id="specName" formControlName="name" placeholder="e.g. Cardiology">
            <label for="specDesc">Description</label>
            <input id="specDesc" formControlName="description" placeholder="Short description">
            <div class="row-btns">
              <button class="btn small" type="submit" [disabled]="specForm.invalid">
                {{ editingSpecId() ? 'Save changes' : 'Add specialization' }}
              </button>
              @if (editingSpecId()) {
                <button class="btn ghost small" type="button" (click)="cancelEditSpec()">Cancel edit</button>
              }
            </div>
          </form>
          <ul class="list">
            @for (spec of specializations(); track spec.id) {
              <li>
                <span><strong>{{ spec.name }}</strong> <em>({{ spec.doctorsCount }} doctors)</em></span>
                <span class="mini">
                  <button class="btn ghost small" (click)="editSpec(spec)">Edit</button>
                  <button class="btn danger small" (click)="deleteSpec(spec)">Delete</button>
                </span>
              </li>
            }
          </ul>
        </section>

        <section class="card panel">
          <h2>Add Doctor</h2>
          <form [formGroup]="doctorForm" (ngSubmit)="createDoctor()">
            <label for="docName">Full name</label>
            <input id="docName" formControlName="fullName" placeholder="e.g. Sara Ahmed">
            <label for="docEmail">Email</label>
            <input id="docEmail" type="email" formControlName="email" placeholder="doctor@clinic.local">
            <label for="docPass">Password</label>
            <input id="docPass" type="password" formControlName="password" placeholder="At least 8 characters">
            <label for="docSpec">Specialization</label>
            <select id="docSpec" formControlName="specializationId">
              <option value="">Choose…</option>
              @for (spec of specializations(); track spec.id) { <option [value]="spec.id">{{ spec.name }}</option> }
            </select>
            <div class="two">
              <div><label for="fee">Fee (EGP)</label><input id="fee" type="number" formControlName="consultationFee" min="0"></div>
              <div><label for="exp">Experience (years)</label><input id="exp" type="number" formControlName="yearsOfExperience" min="0" max="70"></div>
            </div>
            <label for="bio">Bio</label>
            <textarea id="bio" rows="3" formControlName="bio" placeholder="Short professional bio"></textarea>
            <button class="btn" type="submit" [disabled]="doctorForm.invalid || busy()">Create doctor</button>
          </form>
        </section>

        <section class="card panel">
          <h2>Add Working Schedule</h2>
          <form [formGroup]="scheduleForm" (ngSubmit)="addSchedule()">
            <label for="schedDoctor">Doctor</label>
            <select id="schedDoctor" formControlName="doctorId">
              <option value="">Choose…</option>
              @for (doc of doctors(); track doc.id) { <option [value]="doc.id">Dr. {{ displayName(doc.fullName) }}</option> }
            </select>
            <label for="day">Day of week</label>
            <select id="day" formControlName="dayOfWeek">
              @for (day of days; track day.value) { <option [value]="day.value">{{ day.label }}</option> }
            </select>
            <div class="two">
              <div><label for="start">Start (UTC)</label><input id="start" type="time" formControlName="startTime"></div>
              <div><label for="end">End (UTC)</label><input id="end" type="time" formControlName="endTime"></div>
            </div>
            <label for="slot">Slot duration (minutes)</label>
            <input id="slot" type="number" formControlName="slotDurationMinutes" min="5" max="240">
            <button class="btn" type="submit" [disabled]="scheduleForm.invalid || busy()">Add schedule</button>
          </form>
          <p class="hint">Tip: add one window per working day (e.g. Sunday–Thursday, 09:00–13:00).</p>
        </section>
      </div>
    </div>`,
  styles: [`
    .layout { display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 22px; align-items: start; }
    .panel { padding: 26px; }
    .panel h2 { margin-top: 0; font-size: 20px; }
    .panel .btn[type=submit] { margin-top: 18px; }
    .row-btns { display: flex; gap: 10px; margin-top: 16px; }
    .two { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
    .list { list-style: none; padding: 0; margin: 22px 0 0; }
    .list li { display: flex; justify-content: space-between; align-items: center; gap: 10px;
      padding: 11px 0; border-top: 1px solid var(--border); }
    .list em { color: var(--muted); font-style: normal; font-size: 13px; }
    .mini { display: flex; gap: 8px; }
    .hint { color: var(--muted); font-size: 13.5px; line-height: 1.6; }
  `]
})
export class Admin implements OnInit {
  private api = inject(ClinicApiService);
  private fb = inject(FormBuilder);
  private toast = inject(ToastService);
  readonly specializations = signal<Specialization[]>([]);
  readonly doctors = signal<Doctor[]>([]);
  readonly editingSpecId = signal<string | null>(null);
  readonly busy = signal(false);
  readonly days = [
    { value: 0, label: 'Sunday' }, { value: 1, label: 'Monday' }, { value: 2, label: 'Tuesday' },
    { value: 3, label: 'Wednesday' }, { value: 4, label: 'Thursday' }, { value: 5, label: 'Friday' },
    { value: 6, label: 'Saturday' }
  ];
  readonly specForm = this.fb.nonNullable.group({ name: ['', Validators.required], description: [''] });
  readonly doctorForm = this.fb.nonNullable.group({
    fullName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    specializationId: ['', Validators.required],
    consultationFee: [300, [Validators.required, Validators.min(0)]],
    yearsOfExperience: [5, [Validators.required, Validators.min(0), Validators.max(70)]],
    bio: ['']
  });
  readonly scheduleForm = this.fb.nonNullable.group({
    doctorId: ['', Validators.required],
    dayOfWeek: [0, Validators.required],
    startTime: ['09:00', Validators.required],
    endTime: ['13:00', Validators.required],
    slotDurationMinutes: [30, [Validators.required, Validators.min(5), Validators.max(240)]]
  });

  ngOnInit(): void { this.loadAll(); }

  loadAll(): void {
    this.api.getSpecializations().subscribe({ next: s => this.specializations.set(s), error: () => undefined });
    this.api.getDoctors({ pageSize: 100 }).subscribe({ next: p => this.doctors.set(p.items), error: () => undefined });
  }

  saveSpecialization(): void {
    const { name, description } = this.specForm.getRawValue();
    const editing = this.editingSpecId();
    const call = editing
      ? this.api.updateSpecialization(editing, name, description || null)
      : this.api.createSpecialization(name, description || null);
    call.subscribe({
      next: () => { this.toast.success(editing ? 'Specialization updated.' : 'Specialization added.'); this.cancelEditSpec(); this.loadAll(); },
      error: err => this.toast.error(apiErrorMessage(err))
    });
  }
  editSpec(spec: Specialization): void {
    this.editingSpecId.set(spec.id);
    this.specForm.patchValue({ name: spec.name, description: spec.description ?? '' });
  }
  cancelEditSpec(): void { this.editingSpecId.set(null); this.specForm.reset({ name: '', description: '' }); }
  deleteSpec(spec: Specialization): void {
    if (!confirm(`Delete specialization "${spec.name}"?`)) return;
    this.api.deleteSpecialization(spec.id).subscribe({
      next: () => { this.toast.success('Specialization deleted.'); this.loadAll(); },
      error: err => this.toast.error(apiErrorMessage(err))
    });
  }

  createDoctor(): void {
    this.busy.set(true);
    const v = this.doctorForm.getRawValue();
    this.api.createDoctor({ ...v, bio: v.bio || null }).subscribe({
      next: doc => {
        this.busy.set(false);
        this.toast.success(`Dr. ${doc.fullName} created. Now add a working schedule.`);
        this.doctorForm.reset({ consultationFee: 300, yearsOfExperience: 5 });
        this.loadAll();
      },
      error: err => { this.busy.set(false); this.toast.error(apiErrorMessage(err)); }
    });
  }

  addSchedule(): void {
    this.busy.set(true);
    const v = this.scheduleForm.getRawValue();
    this.api.addDoctorSchedule(v.doctorId, {
      dayOfWeek: Number(v.dayOfWeek),
      startTime: `${v.startTime}:00`,
      endTime: `${v.endTime}:00`,
      slotDurationMinutes: v.slotDurationMinutes
    }).subscribe({
      next: () => { this.busy.set(false); this.toast.success('Schedule added.'); },
      error: err => { this.busy.set(false); this.toast.error(apiErrorMessage(err)); }
    });
  }
  readonly displayName = doctorDisplayName;
}
