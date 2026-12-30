using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Application.Common.Models;
using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Appointments;

public sealed record GetAppointmentByIdQuery(Guid Id) : IRequest<Result<AppointmentDto>>;

public sealed class GetAppointmentByIdQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetAppointmentByIdQuery, Result<AppointmentDto>>
{
    public async Task<Result<AppointmentDto>> Handle(
        GetAppointmentByIdQuery request, CancellationToken cancellationToken)
    {
        var appointment = await AppointmentAccess.LoadAsync(db, request.Id, cancellationToken);
        if (appointment is null)
            return Result.Failure<AppointmentDto>(Error.NotFound("Appointment not found."));
        if (!AppointmentAccess.IsOwnerOrDoctorOrAdmin(appointment, currentUser))
            return Result.Failure<AppointmentDto>(Error.Forbidden("You cannot view this appointment."));

        return Result.Success(appointment.ToDto());
    }
}

/// <summary>
/// Appointments visible to the caller: patients see theirs, doctors see theirs,
/// admins see everything. Optional status filter + pagination.
/// </summary>
public sealed record GetMyAppointmentsQuery(
    AppointmentStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 10) : IRequest<Result<PagedResult<AppointmentDto>>>;

public sealed class GetMyAppointmentsQueryValidator : AbstractValidator<GetMyAppointmentsQuery>
{
    public GetMyAppointmentsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetMyAppointmentsQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMyAppointmentsQuery, Result<PagedResult<AppointmentDto>>>
{
    public async Task<Result<PagedResult<AppointmentDto>>> Handle(
        GetMyAppointmentsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<PagedResult<AppointmentDto>>(Error.Unauthorized("You must be logged in."));

        var query = db.Appointments
            .AsNoTracking()
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Specialization)
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .AsQueryable();

        query = currentUser.Role switch
        {
            UserRole.Admin => query,
            UserRole.Doctor => query.Where(a => a.Doctor.UserId == userId),
            _ => query.Where(a => a.Patient.UserId == userId)
        };

        if (request.Status is { } status)
            query = query.Where(a => a.Status == status);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.StartAtUtc)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResult<AppointmentDto>(
            items.Select(a => a.ToDto()).ToList(),
            request.PageNumber, request.PageSize, totalCount));
    }
}
