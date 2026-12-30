using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Entities;
using ClinicBooking.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Appointments;

/// <summary>Shared loading + ownership checks for appointment state changes.</summary>
internal static class AppointmentAccess
{
    public static async Task<Appointment?> LoadAsync(
        IApplicationDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Appointments
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialization)
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public static bool IsOwnerOrDoctorOrAdmin(Appointment appointment, ICurrentUserService currentUser) =>
        currentUser.Role == UserRole.Admin
        || appointment.Patient.UserId == currentUser.UserId
        || appointment.Doctor.UserId == currentUser.UserId;

    public static bool IsDoctorOrAdmin(Appointment appointment, ICurrentUserService currentUser) =>
        currentUser.Role == UserRole.Admin
        || appointment.Doctor.UserId == currentUser.UserId;
}

public sealed record CancelAppointmentCommand(Guid AppointmentId, string? Reason = null)
    : IRequest<Result<AppointmentDto>>;

public sealed class CancelAppointmentCommandValidator : AbstractValidator<CancelAppointmentCommand>
{
    public CancelAppointmentCommandValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class CancelAppointmentCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<CancelAppointmentCommand, Result<AppointmentDto>>
{
    public async Task<Result<AppointmentDto>> Handle(
        CancelAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await AppointmentAccess.LoadAsync(db, request.AppointmentId, cancellationToken);
        if (appointment is null)
            return Result.Failure<AppointmentDto>(Error.NotFound("Appointment not found."));
        if (!AppointmentAccess.IsOwnerOrDoctorOrAdmin(appointment, currentUser))
            return Result.Failure<AppointmentDto>(Error.Forbidden("You cannot cancel this appointment."));
        if (!appointment.IsActive)
            return Result.Failure<AppointmentDto>(
                Error.Conflict($"A {appointment.Status} appointment cannot be cancelled."));

        appointment.Cancel(request.Reason);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(appointment.ToDto());
    }
}

public sealed record RescheduleAppointmentCommand(Guid AppointmentId, DateTime NewStartAtUtc)
    : IRequest<Result<AppointmentDto>>;

public sealed class RescheduleAppointmentCommandValidator : AbstractValidator<RescheduleAppointmentCommand>
{
    public RescheduleAppointmentCommandValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.NewStartAtUtc)
            .Must(start => start > DateTime.UtcNow)
            .WithMessage("New appointment time must be in the future.");
    }
}

public sealed class RescheduleAppointmentCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<RescheduleAppointmentCommand, Result<AppointmentDto>>
{
    public async Task<Result<AppointmentDto>> Handle(
        RescheduleAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await AppointmentAccess.LoadAsync(db, request.AppointmentId, cancellationToken);
        if (appointment is null)
            return Result.Failure<AppointmentDto>(Error.NotFound("Appointment not found."));
        if (!AppointmentAccess.IsOwnerOrDoctorOrAdmin(appointment, currentUser))
            return Result.Failure<AppointmentDto>(Error.Forbidden("You cannot reschedule this appointment."));
        if (!appointment.IsActive)
            return Result.Failure<AppointmentDto>(
                Error.Conflict($"A {appointment.Status} appointment cannot be rescheduled."));

        var newStartUtc = DateTime.SpecifyKind(request.NewStartAtUtc, DateTimeKind.Utc);
        if (newStartUtc <= DateTime.UtcNow)
            return Result.Failure<AppointmentDto>(
                Error.Validation("New appointment time must be in the future."));

        var schedules = await db.DoctorSchedules
            .Where(s => s.DoctorId == appointment.DoctorId)
            .ToListAsync(cancellationToken);
        if (!schedules.Any(s => s.Covers(newStartUtc, appointment.DurationMinutes)))
            return Result.Failure<AppointmentDto>(
                Error.Conflict("The doctor is not available at that time."));

        var newEndUtc = newStartUtc.AddMinutes(appointment.DurationMinutes);
        var doctorBusy = await db.Appointments.AnyAsync(a =>
            a.Id != appointment.Id
            && a.DoctorId == appointment.DoctorId
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed)
            && a.StartAtUtc < newEndUtc
            && newStartUtc < a.StartAtUtc.AddMinutes(a.DurationMinutes), cancellationToken);
        if (doctorBusy)
            return Result.Failure<AppointmentDto>(
                Error.Conflict("This slot is already booked. Please choose another time."));

        appointment.Reschedule(newStartUtc);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(appointment.ToDto());
    }
}

public sealed record ConfirmAppointmentCommand(Guid AppointmentId) : IRequest<Result<AppointmentDto>>;
public sealed record CompleteAppointmentCommand(Guid AppointmentId) : IRequest<Result<AppointmentDto>>;
public sealed record MarkNoShowCommand(Guid AppointmentId) : IRequest<Result<AppointmentDto>>;

/// <summary>Doctor-side transitions: confirm, complete, no-show.</summary>
public sealed class DoctorAppointmentTransitionHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<ConfirmAppointmentCommand, Result<AppointmentDto>>,
      IRequestHandler<CompleteAppointmentCommand, Result<AppointmentDto>>,
      IRequestHandler<MarkNoShowCommand, Result<AppointmentDto>>
{
    public Task<Result<AppointmentDto>> Handle(ConfirmAppointmentCommand request, CancellationToken ct) =>
        TransitionAsync(request.AppointmentId, a => a.Confirm(), ct);

    public Task<Result<AppointmentDto>> Handle(CompleteAppointmentCommand request, CancellationToken ct) =>
        TransitionAsync(request.AppointmentId, a => a.Complete(), ct);

    public Task<Result<AppointmentDto>> Handle(MarkNoShowCommand request, CancellationToken ct) =>
        TransitionAsync(request.AppointmentId, a => a.MarkNoShow(), ct);

    private async Task<Result<AppointmentDto>> TransitionAsync(
        Guid appointmentId, Action<Appointment> transition, CancellationToken cancellationToken)
    {
        var appointment = await AppointmentAccess.LoadAsync(db, appointmentId, cancellationToken);
        if (appointment is null)
            return Result.Failure<AppointmentDto>(Error.NotFound("Appointment not found."));
        if (!AppointmentAccess.IsDoctorOrAdmin(appointment, currentUser))
            return Result.Failure<AppointmentDto>(
                Error.Forbidden("Only the doctor (or an admin) can change this appointment."));

        try
        {
            transition(appointment);
        }
        catch (DomainException ex)
        {
            return Result.Failure<AppointmentDto>(Error.Conflict(ex.Message));
        }

        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(appointment.ToDto());
    }
}
