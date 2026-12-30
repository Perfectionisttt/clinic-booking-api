using ClinicBooking.Domain.Common;

namespace ClinicBooking.Domain.Entities;

/// <summary>Weekly recurring availability window for a doctor, e.g. Monday 09:00-13:00, 30-minute slots.</summary>
public sealed class DoctorSchedule : BaseEntity
{
    private DoctorSchedule() { }

    public DoctorSchedule(Guid doctorId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, int slotDurationMinutes = 30)
    {
        if (endTime <= startTime)
            throw new DomainException("Schedule end time must be after start time.");
        if (slotDurationMinutes is < 5 or > 240)
            throw new DomainException("Slot duration must be between 5 and 240 minutes.");

        DoctorId = doctorId;
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        SlotDurationMinutes = slotDurationMinutes;
    }

    public Guid DoctorId { get; private set; }
    public Doctor Doctor { get; private set; } = null!;
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public int SlotDurationMinutes { get; private set; }

    /// <summary>True when [start, start+duration) fits inside this window on the same weekday.</summary>
    public bool Covers(DateTime startUtc, int durationMinutes)
    {
        if (startUtc.DayOfWeek != DayOfWeek) return false;
        var start = TimeOnly.FromDateTime(startUtc);
        var end = start.AddMinutes(durationMinutes);
        return start >= StartTime && end <= EndTime && end > start;
    }
}
