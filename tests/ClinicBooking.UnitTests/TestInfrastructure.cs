using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Entities;
using ClinicBooking.Domain.Enums;
using ClinicBooking.Infrastructure.Persistence;
using ClinicBooking.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.UnitTests;

/// <summary>Shared fixtures: an isolated InMemory database per test class instance.</summary>
public sealed class TestDb : IDisposable
{
    public ApplicationDbContext Context { get; }
    public Pbkdf2PasswordHasher PasswordHasher { get; } = new();

    public TestDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"clinic-tests-{Guid.NewGuid()}")
            .Options;
        Context = new ApplicationDbContext(options);
        Context.Database.EnsureCreated();
    }

    /// <summary>Creates specialization + doctor (working every day 08:00-20:00) + patient.</summary>
    public async Task<(Doctor Doctor, Patient Patient, User PatientUser)> SeedDoctorAndPatientAsync()
    {
        var specialization = new Specialization("Cardiology", null);
        var doctorUser = new User("doctor@test.local", PasswordHasher.Hash("Doctor123!"),
            "Dr. Test", UserRole.Doctor);
        var doctor = new Doctor(doctorUser.Id, specialization.Id, null, 300m, 10);
        var patientUser = new User("patient@test.local", PasswordHasher.Hash("Patient123!"),
            "Test Patient", UserRole.Patient);
        var patient = new Patient(patientUser.Id, null, null, null);

        Context.AddRange(specialization, doctorUser, doctor, patientUser, patient);
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            Context.DoctorSchedules.Add(new DoctorSchedule(
                doctor.Id, day, new TimeOnly(8, 0), new TimeOnly(20, 0), 30));
        }
        await Context.SaveChangesAsync();
        return (doctor, patient, patientUser);
    }

    /// <summary>A future slot inside working hours (tomorrow 10:00 UTC).</summary>
    public static DateTime TomorrowAt(int hour, int minute = 0) =>
        DateTime.UtcNow.Date.AddDays(1).AddHours(hour).AddMinutes(minute);

    public void Dispose() => Context.Dispose();
}

public sealed class FakeCurrentUser(Guid? userId, UserRole? role) : ICurrentUserService
{
    public Guid? UserId { get; } = userId;
    public string? Email => "test@test.local";
    public UserRole? Role { get; } = role;
    public bool IsAuthenticated => UserId is not null;
}

public sealed class FakeJwtTokenGenerator : IJwtTokenGenerator
{
    public string GenerateToken(User user) => "fake-token";
}
