using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Entities;
using ClinicBooking.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Appointments;

/// <summary>
/// Books an appointment for the logged-in patient.
/// Business rules enforced here:
///  1. The slot must be in the future.
///  2. The doctor must be working then (a DoctorSchedule window covers it).
///  3. No double booking: the doctor cannot have an overlapping active appointment.
///  4. The patient cannot have an overlapping active appointment either.
/// </summary>
public sealed record BookAppointmentCommand(
    Guid DoctorId,
    DateTime StartAtUtc,
    int DurationMinutes = 30,
    string? Reason = null) : IRequest<Result<AppointmentDto>>;

public sealed class BookAppointmentCommandValidator : AbstractValidator<BookAppointmentCommand>
{
    public BookAppointmentCommandValidator()
    {
        RuleFor(x => x.DoctorId).NotEmpty();
        RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 240);
        RuleFor(x => x.Reason).MaximumLength(500);
        RuleFor(x => x.StartAtUtc)
            .Must(start => start > DateTime.UtcNow)
            .WithMessage("Appointment must be booked in the future.");
    }
}

public sealed class BookAppointmentCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<BookAppointmentCommand, Result<AppointmentDto>>
{
    public async Task<Result<AppointmentDto>> Handle(
        BookAppointmentCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<AppointmentDto>(Error.Unauthorized("You must be logged in."));

        var patient = await db.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (patient is null)
            return Result.Failure<AppointmentDto>(
                Error.Forbidden("Only patients can book appointments."));

        var doctor = await db.Doctors
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .Include(d => d.Schedules)
            .FirstOrDefaultAsync(d => d.Id == request.DoctorId && d.IsActive, cancellationToken);
        if (doctor is null)
            return Result.Failure<AppointmentDto>(Error.NotFound("Doctor not found."));

        var startUtc = DateTime.SpecifyKind(request.StartAtUtc, DateTimeKind.Utc);
        if (startUtc <= DateTime.UtcNow)
            return Result.Failure<AppointmentDto>(
                Error.Validation("Appointment must be booked in the future."));

        var isWorking = doctor.Schedules.Any(s => s.Covers(startUtc, request.DurationMinutes));
        if (!isWorking)
            return Result.Failure<AppointmentDto>(
                Error.Conflict("The doctor is not available at that time."));

        var endUtc = startUtc.AddMinutes(request.DurationMinutes);

        var doctorBusy = await db.Appointments.AnyAsync(a =>
            a.DoctorId == doctor.Id
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed)
            && a.StartAtUtc < endUtc
            && startUtc < a.StartAtUtc.AddMinutes(a.DurationMinutes), cancellationToken);
        if (doctorBusy)
            return Result.Failure<AppointmentDto>(
                Error.Conflict("This slot is already booked. Please choose another time."));

        var patientBusy = await db.Appointments.AnyAsync(a =>
            a.PatientId == patient.Id
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed)
            && a.StartAtUtc < endUtc
            && startUtc < a.StartAtUtc.AddMinutes(a.DurationMinutes), cancellationToken);
        if (patientBusy)
            return Result.Failure<AppointmentDto>(
                Error.Conflict("You already have an appointment at that time."));

        var appointment = new Appointment(doctor.Id, patient.Id, startUtc,
            request.DurationMinutes, request.Reason);
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(cancellationToken);

        // Attach navigations for the DTO without another round-trip.
        var created = await db.Appointments
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialization)
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .FirstAsync(a => a.Id == appointment.Id, cancellationToken);

        return Result.Success(created.ToDto());
    }
}
