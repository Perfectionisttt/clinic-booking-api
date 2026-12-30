using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Entities;
using ClinicBooking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Infrastructure.Persistence;

/// <summary>
/// Idempotent seed data: one admin, a few specializations and sample doctors
/// with weekday schedules, so the API is usable immediately after first run.
/// </summary>
public static class DbInitializer
{
    public const string AdminEmail = "admin@clinic.local";
    public const string AdminPassword = "Admin123!";

    public static async Task SeedAsync(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AnyAsync(u => u.Email == AdminEmail, cancellationToken))
        {
            db.Users.Add(new User(AdminEmail, passwordHasher.Hash(AdminPassword),
                "Clinic Admin", UserRole.Admin));
        }

        var specializationNames = new[]
        {
            ("Cardiology", "Heart and cardiovascular system"),
            ("Dermatology", "Skin, hair and nails"),
            ("Pediatrics", "Children's health"),
            ("Orthopedics", "Bones, joints and muscles"),
            ("General Medicine", "Primary care and general checkups")
        };

        foreach (var (name, description) in specializationNames)
        {
            if (!await db.Specializations.AnyAsync(s => s.Name == name, cancellationToken))
                db.Specializations.Add(new Specialization(name, description));
        }
        await db.SaveChangesAsync(cancellationToken);

        if (await db.Doctors.AnyAsync(cancellationToken))
            return;

        var cardiology = await db.Specializations.FirstAsync(s => s.Name == "Cardiology", cancellationToken);
        var pediatrics = await db.Specializations.FirstAsync(s => s.Name == "Pediatrics", cancellationToken);
        var general = await db.Specializations.FirstAsync(s => s.Name == "General Medicine", cancellationToken);

        var samples = new[]
        {
            ("dr.sara@clinic.local", "Dr. Sara Ahmed", cardiology.Id, 500m, 12),
            ("dr.omar@clinic.local", "Dr. Omar Khaled", pediatrics.Id, 350m, 8),
            ("dr.mona@clinic.local", "Dr. Mona Samy", general.Id, 300m, 15)
        };

        foreach (var (email, name, specializationId, fee, experience) in samples)
        {
            var user = new User(email, passwordHasher.Hash("Doctor123!"), name, UserRole.Doctor);
            var doctor = new Doctor(user.Id, specializationId,
                $"Consultant with {experience} years of experience.", fee, experience);
            db.Users.Add(user);
            db.Doctors.Add(doctor);

            // Sunday-Thursday, 09:00-13:00 and 17:00-20:00, 30-minute slots.
            foreach (var day in new[]
                     {
                         DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday,
                         DayOfWeek.Wednesday, DayOfWeek.Thursday
                     })
            {
                db.DoctorSchedules.Add(new DoctorSchedule(
                    doctor.Id, day, new TimeOnly(9, 0), new TimeOnly(13, 0), 30));
                db.DoctorSchedules.Add(new DoctorSchedule(
                    doctor.Id, day, new TimeOnly(17, 0), new TimeOnly(20, 0), 30));
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
