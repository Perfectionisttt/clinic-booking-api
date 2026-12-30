using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Enums;

namespace ClinicBooking.Domain.Entities;

/// <summary>
/// A booked slot. State transitions are guarded here so invalid moves
/// (e.g. cancelling a completed visit) are impossible anywhere in the system.
/// </summary>
public sealed class Appointment : BaseEntity
{
    private Appointment() { }

    public Appointment(Guid doctorId, Guid patientId, DateTime startAtUtc, int durationMinutes, string? reason)
    {
        DoctorId = doctorId;
        PatientId = patientId;
        StartAtUtc = DateTime.SpecifyKind(startAtUtc, DateTimeKind.Utc);
        DurationMinutes = durationMinutes;
        Reason = reason?.Trim();
        Status = AppointmentStatus.Pending;
    }

    public Guid DoctorId { get; private set; }
    public Doctor Doctor { get; private set; } = null!;
    public Guid PatientId { get; private set; }
    public Patient Patient { get; private set; } = null!;
    public DateTime StartAtUtc { get; private set; }
    public int DurationMinutes { get; private set; }
    public DateTime EndAtUtc => StartAtUtc.AddMinutes(DurationMinutes);
    public string? Reason { get; private set; }
    public string? CancellationReason { get; private set; }
    public AppointmentStatus Status { get; private set; }

    public bool IsActive => Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed;

    public bool Overlaps(DateTime startUtc, int durationMinutes)
    {
        var endUtc = startUtc.AddMinutes(durationMinutes);
        return IsActive && StartAtUtc < endUtc && startUtc < EndAtUtc;
    }

    public void Confirm()
    {
        Ensure(Status == AppointmentStatus.Pending, "Only a pending appointment can be confirmed.");
        Status = AppointmentStatus.Confirmed;
        MarkUpdated();
    }

    public void Complete()
    {
        Ensure(Status == AppointmentStatus.Confirmed, "Only a confirmed appointment can be completed.");
        Status = AppointmentStatus.Completed;
        MarkUpdated();
    }

    public void MarkNoShow()
    {
        Ensure(Status == AppointmentStatus.Confirmed, "Only a confirmed appointment can be marked as no-show.");
        Status = AppointmentStatus.NoShow;
        MarkUpdated();
    }

    public void Cancel(string? reason)
    {
        Ensure(IsActive, "Only a pending or confirmed appointment can be cancelled.");
        Status = AppointmentStatus.Cancelled;
        CancellationReason = reason?.Trim();
        MarkUpdated();
    }

    public void Reschedule(DateTime newStartAtUtc)
    {
        Ensure(IsActive, "Only a pending or confirmed appointment can be rescheduled.");
        StartAtUtc = DateTime.SpecifyKind(newStartAtUtc, DateTimeKind.Utc);
        Status = AppointmentStatus.Pending; // doctor must re-confirm the new slot
        MarkUpdated();
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition) throw new DomainException(message);
    }
}
