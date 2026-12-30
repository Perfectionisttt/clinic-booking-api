using ClinicBooking.Application.Features.Appointments;
using ClinicBooking.Application.Features.Auth;
using ClinicBooking.Application.Features.Specializations;
using ClinicBooking.Domain.Enums;

namespace ClinicBooking.UnitTests;

public sealed class AuthAndValidationTests
{
    [Fact]
    public async Task Register_ThenLogin_WithCorrectPassword_Succeeds()
    {
        using var db = new TestDb();
        var register = new RegisterCommandHandler(db.Context, db.PasswordHasher, new FakeJwtTokenGenerator());
        var login = new LoginCommandHandler(db.Context, db.PasswordHasher, new FakeJwtTokenGenerator());

        var registered = await register.Handle(
            new RegisterCommand("new@test.local", "Patient123!", "New Patient", null, null),
            CancellationToken.None);
        var loggedIn = await login.Handle(
            new LoginCommand("new@test.local", "Patient123!"), CancellationToken.None);

        Assert.True(registered.IsSuccess);
        Assert.True(loggedIn.IsSuccess);
        Assert.Equal("Patient", loggedIn.Value!.Role);
    }

    [Fact]
    public async Task Login_WithWrongPassword_IsUnauthorized()
    {
        using var db = new TestDb();
        var register = new RegisterCommandHandler(db.Context, db.PasswordHasher, new FakeJwtTokenGenerator());
        await register.Handle(
            new RegisterCommand("user@test.local", "Patient123!", "User", null, null),
            CancellationToken.None);

        var login = new LoginCommandHandler(db.Context, db.PasswordHasher, new FakeJwtTokenGenerator());
        var result = await login.Handle(
            new LoginCommand("user@test.local", "WrongPass123!"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Unauthorized", result.Error.Code);
    }

    [Fact]
    public async Task CreateSpecialization_DuplicateName_IsConflict()
    {
        using var db = new TestDb();
        var handler = new CreateSpecializationCommandHandler(db.Context);

        var first = await handler.Handle(
            new CreateSpecializationCommand("Cardiology", null), CancellationToken.None);
        var duplicate = await handler.Handle(
            new CreateSpecializationCommand("cardiology", null), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(duplicate.IsFailure);
        Assert.Equal("Conflict", duplicate.Error.Code);
    }

    [Fact]
    public void BookAppointmentValidator_PastDate_FailsValidation()
    {
        var validator = new BookAppointmentCommandValidator();
        var result = validator.Validate(new BookAppointmentCommand(
            Guid.NewGuid(), DateTime.UtcNow.AddDays(-1), 30));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(BookAppointmentCommand.StartAtUtc));
    }

    [Fact]
    public void RegisterValidator_WeakPassword_FailsValidation()
    {
        var validator = new RegisterCommandValidator();
        var result = validator.Validate(new RegisterCommand(
            "a@test.local", "weak", "A", null, null));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void AppointmentStateMachine_InvalidTransition_Throws()
    {
        var appointment = new Domain.Entities.Appointment(
            Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(1), 30, null);

        // Cannot complete a still-pending appointment.
        Assert.Throws<Domain.Common.DomainException>(() => appointment.Complete());

        appointment.Confirm();
        appointment.Complete();
        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
        Assert.Throws<Domain.Common.DomainException>(() => appointment.Cancel(null));
    }
}
