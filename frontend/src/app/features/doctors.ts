import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ClinicApiService } from '../core/clinic-api.service';
import { Doctor, Specialization } from '../core/models';
import { DoctorCard } from '../shared/doctor-card';

@Component({
  selector: 'app-doctors',
  imports: [FormsModule, DoctorCard],
  template: `
    <div class="container">
      <h1 class="page-title">Our Doctors</h1>
      <p class="page-sub">Search, filter by specialization, and book your visit.</p>

      <div class="card filters">
        <input type="search" placeholder="Search by doctor name…" [(ngModel)]="search" (ngModelChange)="reload(1)">
        <select [(ngModel)]="specializationId" (ngModelChange)="reload(1)">
          <option value="">All specializations</option>
          @for (spec of specializations(); track spec.id) { <option [value]="spec.id">{{ spec.name }}</option> }
        </select>
        <select [(ngModel)]="sort" (ngModelChange)="reload(1)">
          <option value="name">Sort: Name</option>
          <option value="fee">Sort: Fee (low → high)</option>
          <option value="fee-desc">Sort: Fee (high → low)</option>
          <option value="experience-desc">Sort: Experience</option>
        </select>
      </div>

      @if (loading()) { <div class="spinner"></div> }
      @else if (doctors().length === 0) { <div class="empty">No doctors match your search. Try different filters.</div> }
      @else {
        <div class="grid">
          @for (doctor of doctors(); track doctor.id) { <app-doctor-card [doctor]="doctor" /> }
        </div>
        <div class="pager">
          <button class="btn ghost small" [disabled]="page() <= 1" (click)="reload(page() - 1)">← Previous</button>
          <span>Page {{ page() }} of {{ totalPages() }} ({{ totalCount() }} doctors)</span>
          <button class="btn ghost small" [disabled]="page() >= totalPages()" (click)="reload(page() + 1)">Next →</button>
        </div>
      }
    </div>`,
  styles: [`
    .filters { display: grid; grid-template-columns: 2fr 1fr 1fr; gap: 14px; padding: 18px; margin-bottom: 28px; }
    .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(250px, 1fr)); gap: 20px; }
    .pager { display: flex; align-items: center; justify-content: center; gap: 18px; margin-top: 34px; color: var(--muted); font-weight: 600; }
    @media (max-width: 760px) { .filters { grid-template-columns: 1fr; } }
  `]
})
export class Doctors implements OnInit {
  private api = inject(ClinicApiService);
  private route = inject(ActivatedRoute);
  readonly specializations = signal<Specialization[]>([]);
  readonly doctors = signal<Doctor[]>([]);
  readonly loading = signal(true);
  readonly page = signal(1);
  readonly totalPages = signal(1);
  readonly totalCount = signal(0);
  search = '';
  specializationId = '';
  sort = 'name';

  ngOnInit(): void {
    this.specializationId = this.route.snapshot.queryParamMap.get('specializationId') ?? '';
    this.api.getSpecializations().subscribe({ next: s => this.specializations.set(s), error: () => undefined });
    this.reload(1);
  }

  reload(page: number): void {
    this.loading.set(true);
    const [sortBy, dir] = this.sort.split('-');
    this.api.getDoctors({
      search: this.search || undefined,
      specializationId: this.specializationId || undefined,
      sortBy, sortDescending: dir === 'desc', pageNumber: page, pageSize: 9
    }).subscribe({
      next: result => {
        this.doctors.set(result.items);
        this.page.set(result.pageNumber);
        this.totalPages.set(Math.max(result.totalPages, 1));
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }
}
