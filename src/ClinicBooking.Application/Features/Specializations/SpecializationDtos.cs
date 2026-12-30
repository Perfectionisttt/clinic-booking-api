using ClinicBooking.Domain.Entities;

namespace ClinicBooking.Application.Features.Specializations;

public sealed record SpecializationDto(Guid Id, string Name, string? Description, int DoctorsCount);

public static class SpecializationMappings
{
    public static SpecializationDto ToDto(this Specialization s) =>
        new(s.Id, s.Name, s.Description, s.Doctors.Count);
}
