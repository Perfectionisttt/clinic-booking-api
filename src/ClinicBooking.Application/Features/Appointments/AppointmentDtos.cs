using ClinicBooking.Domain.Entities;

namespace ClinicBooking.Application.Features.Appointments;

public sealed record AppointmentDto(
    Guid Id,
    Guid DoctorId,
    string DoctorName,
    string SpecializationName,
    Guid PatientId,
    string PatientName,
    DateTime StartAtUtc,
    int DurationMinutes,
    string Status,
    string? Reason);

public static class AppointmentMappings
{
    public static AppointmentDto ToDto(this Appointment a) => new(
        a.Id,
        a.DoctorId,
        a.Doctor.User.FullName,
        a.Doctor.Specialization.Name,
        a.PatientId,
        a.Patient.User.FullName,
        a.StartAtUtc,
        a.DurationMinutes,
        a.Status.ToString(),
        a.Reason);
}
