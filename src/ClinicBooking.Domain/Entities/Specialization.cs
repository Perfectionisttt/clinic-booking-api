using ClinicBooking.Domain.Common;

namespace ClinicBooking.Domain.Entities;

/// <summary>A medical specialization, e.g. Cardiology.</summary>
public sealed class Specialization : BaseEntity
{
    private Specialization() { }

    public Specialization(string name, string? description)
    {
        Name = name.Trim();
        Description = description?.Trim();
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    public ICollection<Doctor> Doctors { get; private set; } = new List<Doctor>();

    public void Update(string name, string? description)
    {
        Name = name.Trim();
        Description = description?.Trim();
        MarkUpdated();
    }
}
