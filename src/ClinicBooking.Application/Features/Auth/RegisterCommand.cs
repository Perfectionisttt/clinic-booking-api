using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Entities;
using ClinicBooking.Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Auth;

/// <summary>Self-registration for patients. Doctor accounts are created by an admin.</summary>
public sealed record RegisterCommand(
    string Email,
    string Password,
    string FullName,
    DateOnly? DateOfBirth,
    string? PhoneNumber) : IRequest<Result<AuthResponseDto>>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PhoneNumber).MaximumLength(30);
    }
}

public sealed class RegisterCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator tokenGenerator)
    : IRequestHandler<RegisterCommand, Result<AuthResponseDto>>
{
    public async Task<Result<AuthResponseDto>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            return Result.Failure<AuthResponseDto>(Error.Conflict("An account with this email already exists."));

        var user = new User(email, passwordHasher.Hash(request.Password), request.FullName, UserRole.Patient);
        var patient = new Patient(user.Id, request.DateOfBirth, request.PhoneNumber, bloodType: null);

        db.Users.Add(user);
        db.Patients.Add(patient);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success(new AuthResponseDto(
            user.Id, user.Email, user.FullName, user.Role.ToString(), tokenGenerator.GenerateToken(user)));
    }
}
