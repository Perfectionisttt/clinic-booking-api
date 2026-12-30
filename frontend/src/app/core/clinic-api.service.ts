import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Appointment, Doctor, DoctorDaySchedule, PagedResult, Patient, Specialization } from './models';

/** One typed method per API endpoint — components never build URLs themselves. */
@Injectable({ providedIn: 'root' })
export class ClinicApiService {
  private readonly base = environment.apiUrl;
  constructor(private http: HttpClient) {}

  getSpecializations(): Observable<Specialization[]> {
    return this.http.get<Specialization[]>(`${this.base}/specializations`);
  }
  createSpecialization(name: string, description: string | null): Observable<Specialization> {
    return this.http.post<Specialization>(`${this.base}/specializations`, { name, description });
  }
  updateSpecialization(id: string, name: string, description: string | null): Observable<Specialization> {
    return this.http.put<Specialization>(`${this.base}/specializations/${id}`, { name, description });
  }
  deleteSpecialization(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/specializations/${id}`);
  }

  getDoctors(opts: { search?: string; specializationId?: string; sortBy?: string; sortDescending?: boolean; pageNumber?: number; pageSize?: number }): Observable<PagedResult<Doctor>> {
    let params = new HttpParams();
    if (opts.search) params = params.set('search', opts.search);
    if (opts.specializationId) params = params.set('specializationId', opts.specializationId);
    params = params.set('sortBy', opts.sortBy ?? 'name')
      .set('sortDescending', String(opts.sortDescending ?? false))
      .set('pageNumber', String(opts.pageNumber ?? 1))
      .set('pageSize', String(opts.pageSize ?? 9));
    return this.http.get<PagedResult<Doctor>>(`${this.base}/doctors`, { params });
  }
  getDoctor(id: string): Observable<Doctor> { return this.http.get<Doctor>(`${this.base}/doctors/${id}`); }
  getDoctorDaySchedule(id: string, date: string): Observable<DoctorDaySchedule> {
    return this.http.get<DoctorDaySchedule>(`${this.base}/doctors/${id}/schedule`, { params: { date } });
  }
  createDoctor(payload: object): Observable<Doctor> { return this.http.post<Doctor>(`${this.base}/doctors`, payload); }
  addDoctorSchedule(doctorId: string, payload: object): Observable<unknown> {
    return this.http.post(`${this.base}/doctors/${doctorId}/schedules`, payload);
  }

  getMyProfile(): Observable<Patient> { return this.http.get<Patient>(`${this.base}/patients/me`); }
  updateMyProfile(payload: object): Observable<Patient> { return this.http.put<Patient>(`${this.base}/patients/me`, payload); }

  bookAppointment(doctorId: string, startAtUtc: string, durationMinutes: number, reason: string | null): Observable<Appointment> {
    return this.http.post<Appointment>(`${this.base}/appointments`, { doctorId, startAtUtc, durationMinutes, reason });
  }
  /** Patients see their own, doctors see theirs, admins see all (enforced by the API). */
  getMyAppointments(status?: string, pageNumber = 1, pageSize = 50): Observable<PagedResult<Appointment>> {
    let params = new HttpParams().set('pageNumber', String(pageNumber)).set('pageSize', String(pageSize));
    if (status) params = params.set('status', status);
    return this.http.get<PagedResult<Appointment>>(`${this.base}/appointments/my`, { params });
  }
  cancelAppointment(id: string, reason?: string): Observable<Appointment> {
    return this.http.post<Appointment>(`${this.base}/appointments/${id}/cancel`, { reason: reason ?? null });
  }
  rescheduleAppointment(id: string, newStartAtUtc: string): Observable<Appointment> {
    return this.http.post<Appointment>(`${this.base}/appointments/${id}/reschedule`, { newStartAtUtc });
  }
  confirmAppointment(id: string): Observable<Appointment> { return this.http.post<Appointment>(`${this.base}/appointments/${id}/confirm`, {}); }
  completeAppointment(id: string): Observable<Appointment> { return this.http.post<Appointment>(`${this.base}/appointments/${id}/complete`, {}); }
  noShowAppointment(id: string): Observable<Appointment> { return this.http.post<Appointment>(`${this.base}/appointments/${id}/no-show`, {}); }
}
