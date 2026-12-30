using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Patients;

public sealed record PatientDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    DateOnly? DateOfBirth,
    string? PhoneNumber,
    string? BloodType);

public static class PatientMappings
{
    public static PatientDto ToDto(this Patient p) => new(
        p.Id, p.UserId, p.User.FullName, p.User.Email,
        p.DateOfBirth, p.PhoneNumber, p.BloodType);
}

public sealed record GetMyPatientProfileQuery : IRequest<Result<PatientDto>>;

public sealed class GetMyPatientProfileQueryHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMyPatientProfileQuery, Result<PatientDto>>
{
    public async Task<Result<PatientDto>> Handle(
        GetMyPatientProfileQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<PatientDto>(Error.Unauthorized("You must be logged in."));

        var patient = await db.Patients
            .AsNoTracking()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        return patient is null
            ? Result.Failure<PatientDto>(Error.NotFound("Patient profile not found."))
            : Result.Success(patient.ToDto());
    }
}

public sealed record UpdateMyPatientProfileCommand(
    DateOnly? DateOfBirth,
    string? PhoneNumber,
    string? BloodType) : IRequest<Result<PatientDto>>;

public sealed class UpdateMyPatientProfileCommandValidator
    : AbstractValidator<UpdateMyPatientProfileCommand>
{
    public UpdateMyPatientProfileCommandValidator()
    {
        RuleFor(x => x.PhoneNumber).MaximumLength(30);
        RuleFor(x => x.BloodType).MaximumLength(5);
        RuleFor(x => x.DateOfBirth)
            .Must(d => d is null || d.Value < DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Date of birth must be in the past.");
    }
}

public sealed class UpdateMyPatientProfileCommandHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateMyPatientProfileCommand, Result<PatientDto>>
{
    public async Task<Result<PatientDto>> Handle(
        UpdateMyPatientProfileCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<PatientDto>(Error.Unauthorized("You must be logged in."));

        var patient = await db.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (patient is null)
            return Result.Failure<PatientDto>(Error.NotFound("Patient profile not found."));

        patient.UpdateProfile(request.DateOfBirth, request.PhoneNumber, request.BloodType);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(patient.ToDto());
    }
}
