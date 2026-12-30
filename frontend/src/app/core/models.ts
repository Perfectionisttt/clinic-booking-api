/** TypeScript mirrors of the API DTOs (ClinicBooking.Application). Keep in sync with the backend. */
export type UserRole = 'Admin' | 'Doctor' | 'Patient';
export type AppointmentStatus = 'Pending' | 'Confirmed' | 'Completed' | 'Cancelled' | 'NoShow';

export interface AuthResponse { userId: string; email: string; fullName: string; role: UserRole; token: string; }
export interface Specialization { id: string; name: string; description: string | null; doctorsCount: number; }
export interface Doctor {
  id: string; userId: string; fullName: string; email: string;
  specializationId: string; specializationName: string; bio: string | null;
  consultationFee: number; yearsOfExperience: number;
}
export interface DoctorSchedule { id: string; doctorId: string; dayOfWeek: string; startTime: string; endTime: string; slotDurationMinutes: number; }
export interface BookedSlot { appointmentId: string; startAtUtc: string; durationMinutes: number; status: string; }
export interface DoctorDaySchedule { doctorId: string; date: string; workingWindows: DoctorSchedule[]; bookedSlots: BookedSlot[]; }
export interface Patient { id: string; userId: string; fullName: string; email: string; dateOfBirth: string | null; phoneNumber: string | null; bloodType: string | null; }
export interface Appointment {
  id: string; doctorId: string; doctorName: string; specializationName: string;
  patientId: string; patientName: string; startAtUtc: string;
  durationMinutes: number; status: AppointmentStatus; reason: string | null;
}
export interface PagedResult<T> { items: T[]; pageNumber: number; pageSize: number; totalCount: number; totalPages: number; hasPreviousPage: boolean; hasNextPage: boolean; }
/** RFC 7807 ProblemDetails returned by the API on errors. */
export interface ProblemDetails { status?: number; title?: string; detail?: string; }

/** Seed names already contain a "Dr." prefix; normalize for display. */
export function doctorDisplayName(fullName: string): string {
  return fullName.replace(/^Dr\.?\s+/i, '');
}
