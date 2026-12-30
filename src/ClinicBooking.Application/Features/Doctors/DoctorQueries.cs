using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Application.Common.Models;
using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Doctors;

public sealed record GetDoctorByIdQuery(Guid Id) : IRequest<Result<DoctorDto>>;

public sealed class GetDoctorByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDoctorByIdQuery, Result<DoctorDto>>
{
    public async Task<Result<DoctorDto>> Handle(GetDoctorByIdQuery request, CancellationToken cancellationToken)
    {
        var doctor = await db.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken);

        return doctor is null
            ? Result.Failure<DoctorDto>(Error.NotFound("Doctor not found."))
            : Result.Success(doctor.ToDto());
    }
}

/// <summary>List doctors with search, specialization filter, sorting and pagination.</summary>
public sealed record GetDoctorsQuery(
    string? Search = null,
    Guid? SpecializationId = null,
    string SortBy = "name",          // name | fee | experience
    bool SortDescending = false,
    int PageNumber = 1,
    int PageSize = 10) : IRequest<Result<PagedResult<DoctorDto>>>;

public sealed class GetDoctorsQueryValidator : AbstractValidator<GetDoctorsQuery>
{
    public GetDoctorsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.SortBy).Must(s => s is "name" or "fee" or "experience")
            .WithMessage("SortBy must be one of: name, fee, experience.");
    }
}

public sealed class GetDoctorsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDoctorsQuery, Result<PagedResult<DoctorDto>>>
{
    public async Task<Result<PagedResult<DoctorDto>>> Handle(
        GetDoctorsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Specialization)
            .Where(d => d.IsActive);

        if (request.SpecializationId is { } specializationId)
            query = query.Where(d => d.SpecializationId == specializationId);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = query.Where(d =>
                d.User.FullName.ToLower().Contains(term) ||
                d.Specialization.Name.ToLower().Contains(term));
        }

        query = (request.SortBy, request.SortDescending) switch
        {
            ("fee", false) => query.OrderBy(d => d.ConsultationFee),
            ("fee", true) => query.OrderByDescending(d => d.ConsultationFee),
            ("experience", false) => query.OrderBy(d => d.YearsOfExperience),
            ("experience", true) => query.OrderByDescending(d => d.YearsOfExperience),
            (_, true) => query.OrderByDescending(d => d.User.FullName),
            _ => query.OrderBy(d => d.User.FullName)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResult<DoctorDto>(
            items.Select(d => d.ToDto()).ToList(),
            request.PageNumber, request.PageSize, totalCount));
    }
}

/// <summary>A doctor's working windows and booked slots for one calendar day.</summary>
public sealed record GetDoctorDayScheduleQuery(Guid DoctorId, DateOnly Date)
    : IRequest<Result<DoctorDayScheduleDto>>;

public sealed class GetDoctorDayScheduleQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDoctorDayScheduleQuery, Result<DoctorDayScheduleDto>>
{
    public async Task<Result<DoctorDayScheduleDto>> Handle(
        GetDoctorDayScheduleQuery request, CancellationToken cancellationToken)
    {
        if (!await db.Doctors.AnyAsync(d => d.Id == request.DoctorId, cancellationToken))
            return Result.Failure<DoctorDayScheduleDto>(Error.NotFound("Doctor not found."));

        var dayStart = request.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = dayStart.AddDays(1);

        var windows = await db.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == request.DoctorId && s.DayOfWeek == request.Date.DayOfWeek)
            .OrderBy(s => s.StartTime)
            .ToListAsync(cancellationToken);

        var booked = await db.Appointments
            .AsNoTracking()
            .Where(a => a.DoctorId == request.DoctorId
                        && a.StartAtUtc >= dayStart && a.StartAtUtc < dayEnd
                        && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed))
            .OrderBy(a => a.StartAtUtc)
            .ToListAsync(cancellationToken);

        return Result.Success(new DoctorDayScheduleDto(
            request.DoctorId,
            request.Date,
            windows.Select(w => w.ToDto()).ToList(),
            booked.Select(a => new BookedSlotDto(a.Id, a.StartAtUtc, a.DurationMinutes, a.Status.ToString())).ToList()));
    }
}
