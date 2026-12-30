using ClinicBooking.Domain.Entities;

namespace ClinicBooking.Application.Features.Doctors;

public sealed record DoctorDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    Guid SpecializationId,
    string SpecializationName,
    string? Bio,
    decimal ConsultationFee,
    int YearsOfExperience);

public sealed record DoctorScheduleDto(
    Guid Id,
    Guid DoctorId,
    string DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes);

public sealed record DoctorDayScheduleDto(
    Guid DoctorId,
    DateOnly Date,
    IReadOnlyList<DoctorScheduleDto> WorkingWindows,
    IReadOnlyList<BookedSlotDto> BookedSlots);

public sealed record BookedSlotDto(Guid AppointmentId, DateTime StartAtUtc, int DurationMinutes, string Status);

public static class DoctorMappings
{
    public static DoctorDto ToDto(this Doctor d) => new(
        d.Id, d.UserId, d.User.FullName, d.User.Email,
        d.SpecializationId, d.Specialization.Name,
        d.Bio, d.ConsultationFee, d.YearsOfExperience);

    public static DoctorScheduleDto ToDto(this DoctorSchedule s) => new(
        s.Id, s.DoctorId, s.DayOfWeek.ToString(), s.StartTime, s.EndTime, s.SlotDurationMinutes);
}
