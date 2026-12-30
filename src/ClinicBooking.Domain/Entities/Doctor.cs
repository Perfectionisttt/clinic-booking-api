using ClinicBooking.Domain.Common;

namespace ClinicBooking.Domain.Entities;

public sealed class Doctor : BaseEntity
{
    private Doctor() { }

    public Doctor(Guid userId, Guid specializationId, string? bio, decimal consultationFee, int yearsOfExperience)
    {
        UserId = userId;
        SpecializationId = specializationId;
        Bio = bio?.Trim();
        ConsultationFee = consultationFee;
        YearsOfExperience = yearsOfExperience;
    }

    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;
    public Guid SpecializationId { get; private set; }
    public Specialization Specialization { get; private set; } = null!;
    public string? Bio { get; private set; }
    public decimal ConsultationFee { get; private set; }
    public int YearsOfExperience { get; private set; }
    public bool IsActive { get; private set; } = true;

    public ICollection<DoctorSchedule> Schedules { get; private set; } = new List<DoctorSchedule>();
    public ICollection<Appointment> Appointments { get; private set; } = new List<Appointment>();

    public void UpdateProfile(string? bio, decimal consultationFee, int yearsOfExperience, Guid specializationId)
    {
        Bio = bio?.Trim();
        ConsultationFee = consultationFee;
        YearsOfExperience = yearsOfExperience;
        SpecializationId = specializationId;
        MarkUpdated();
    }
}
