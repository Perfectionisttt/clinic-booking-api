using ClinicBooking.Domain.Common;

namespace ClinicBooking.Domain.Entities;

public sealed class Patient : BaseEntity
{
    private Patient() { }

    public Patient(Guid userId, DateOnly? dateOfBirth, string? phoneNumber, string? bloodType)
    {
        UserId = userId;
        DateOfBirth = dateOfBirth;
        PhoneNumber = phoneNumber?.Trim();
        BloodType = bloodType?.Trim();
    }

    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;
    public DateOnly? DateOfBirth { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? BloodType { get; private set; }

    public ICollection<Appointment> Appointments { get; private set; } = new List<Appointment>();

    public void UpdateProfile(DateOnly? dateOfBirth, string? phoneNumber, string? bloodType)
    {
        DateOfBirth = dateOfBirth;
        PhoneNumber = phoneNumber?.Trim();
        BloodType = bloodType?.Trim();
        MarkUpdated();
    }
}
