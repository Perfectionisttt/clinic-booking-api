using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Entities;
using ClinicBooking.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Doctors;

/// <summary>Admin creates a doctor account together with the doctor profile.</summary>
public sealed record CreateDoctorCommand(
    string Email,
    string Password,
    string FullName,
    Guid SpecializationId,
    string? Bio,
    decimal ConsultationFee,
    int YearsOfExperience) : IRequest<Result<DoctorDto>>;

public sealed class CreateDoctorCommandValidator : AbstractValidator<CreateDoctorCommand>
{
    public CreateDoctorCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.SpecializationId).NotEmpty();
        RuleFor(x => x.ConsultationFee).GreaterThanOrEqualTo(0);
        RuleFor(x => x.YearsOfExperience).InclusiveBetween(0, 70);
        RuleFor(x => x.Bio).MaximumLength(1000);
    }
}

public sealed class CreateDoctorCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher)
    : IRequestHandler<CreateDoctorCommand, Result<DoctorDto>>
{
    public async Task<Result<DoctorDto>> Handle(CreateDoctorCommand request, CancellationToken cancellationToken)
    {
        var specialization = await db.Specializations
            .FirstOrDefaultAsync(s => s.Id == request.SpecializationId, cancellationToken);
        if (specialization is null)
            return Result.Failure<DoctorDto>(Error.NotFound("Specialization not found."));

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            return Result.Failure<DoctorDto>(Error.Conflict("An account with this email already exists."));

        var user = new User(email, passwordHasher.Hash(request.Password), request.FullName, UserRole.Doctor);
        var doctor = new Doctor(user.Id, specialization.Id, request.Bio,
            request.ConsultationFee, request.YearsOfExperience);

        db.Users.Add(user);
        db.Doctors.Add(doctor);
        await db.SaveChangesAsync(cancellationToken);

        // Navigation properties for the DTO.
        var created = await db.Doctors
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .FirstAsync(d => d.Id == doctor.Id, cancellationToken);
        return Result.Success(created.ToDto());
    }
}

public sealed record AddDoctorScheduleCommand(
    Guid DoctorId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes = 30) : IRequest<Result<DoctorScheduleDto>>;

public sealed class AddDoctorScheduleCommandValidator : AbstractValidator<AddDoctorScheduleCommand>
{
    public AddDoctorScheduleCommandValidator()
    {
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime)
            .WithMessage("End time must be after start time.");
        RuleFor(x => x.SlotDurationMinutes).InclusiveBetween(5, 240);
    }
}

public sealed class AddDoctorScheduleCommandHandler(IApplicationDbContext db)
    : IRequestHandler<AddDoctorScheduleCommand, Result<DoctorScheduleDto>>
{
    public async Task<Result<DoctorScheduleDto>> Handle(
        AddDoctorScheduleCommand request, CancellationToken cancellationToken)
    {
        if (!await db.Doctors.AnyAsync(d => d.Id == request.DoctorId, cancellationToken))
            return Result.Failure<DoctorScheduleDto>(Error.NotFound("Doctor not found."));

        var overlaps = await db.DoctorSchedules.AnyAsync(s =>
            s.DoctorId == request.DoctorId &&
            s.DayOfWeek == request.DayOfWeek &&
            s.StartTime < request.EndTime &&
            request.StartTime < s.EndTime, cancellationToken);
        if (overlaps)
            return Result.Failure<DoctorScheduleDto>(
                Error.Conflict("This window overlaps an existing schedule for that day."));

        var schedule = new DoctorSchedule(request.DoctorId, request.DayOfWeek,
            request.StartTime, request.EndTime, request.SlotDurationMinutes);
        db.DoctorSchedules.Add(schedule);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(schedule.ToDto());
    }
}
