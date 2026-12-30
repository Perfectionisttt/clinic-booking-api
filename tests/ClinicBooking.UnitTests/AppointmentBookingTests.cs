using ClinicBooking.Application.Features.Appointments;
using ClinicBooking.Domain.Enums;

namespace ClinicBooking.UnitTests;

public sealed class AppointmentBookingTests
{
    [Fact]
    public async Task BookAppointment_WithValidSlot_Succeeds()
    {
        using var db = new TestDb();
        var (doctor, _, patientUser) = await db.SeedDoctorAndPatientAsync();
        var handler = new BookAppointmentCommandHandler(
            db.Context, new FakeCurrentUser(patientUser.Id, UserRole.Patient));

        var result = await handler.Handle(
            new BookAppointmentCommand(doctor.Id, TestDb.TomorrowAt(10), 30, "Checkup"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Pending", result.Value!.Status);
        Assert.Equal(doctor.Id, result.Value.DoctorId);
    }

    [Fact]
    public async Task BookAppointment_DoubleBookingSameSlot_IsRejected()
    {
        using var db = new TestDb();
        var (doctor, _, patientUser) = await db.SeedDoctorAndPatientAsync();
        var handler = new BookAppointmentCommandHandler(
            db.Context, new FakeCurrentUser(patientUser.Id, UserRole.Patient));
        var slot = TestDb.TomorrowAt(10);

        var first = await handler.Handle(
            new BookAppointmentCommand(doctor.Id, slot, 30), CancellationToken.None);
        var second = await handler.Handle(
            new BookAppointmentCommand(doctor.Id, slot.AddMinutes(15), 30), CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsFailure);
        Assert.Equal("Conflict", second.Error.Code);
    }

    [Fact]
    public async Task BookAppointment_InThePast_IsRejected()
    {
        using var db = new TestDb();
        var (doctor, _, patientUser) = await db.SeedDoctorAndPatientAsync();
        var handler = new BookAppointmentCommandHandler(
            db.Context, new FakeCurrentUser(patientUser.Id, UserRole.Patient));

        var result = await handler.Handle(
            new BookAppointmentCommand(doctor.Id, DateTime.UtcNow.AddHours(-1), 30),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Validation", result.Error.Code);
    }

    [Fact]
    public async Task BookAppointment_OutsideWorkingHours_IsRejected()
    {
        using var db = new TestDb();
        var (doctor, _, patientUser) = await db.SeedDoctorAndPatientAsync();
        var handler = new BookAppointmentCommandHandler(
            db.Context, new FakeCurrentUser(patientUser.Id, UserRole.Patient));

        // Doctor works 08:00-20:00; 21:00 is outside.
        var result = await handler.Handle(
            new BookAppointmentCommand(doctor.Id, TestDb.TomorrowAt(21), 30),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Conflict", result.Error.Code);
    }

    [Fact]
    public async Task CancelAppointment_CompletedAppointment_CannotBeCancelled()
    {
        using var db = new TestDb();
        var (doctor, patient, patientUser) = await db.SeedDoctorAndPatientAsync();

        var appointment = new Domain.Entities.Appointment(
            doctor.Id, patient.Id, TestDb.TomorrowAt(10), 30, null);
        appointment.Confirm();
        appointment.Complete();
        db.Context.Appointments.Add(appointment);
        await db.Context.SaveChangesAsync();

        var handler = new CancelAppointmentCommandHandler(
            db.Context, new FakeCurrentUser(patientUser.Id, UserRole.Patient));
        var result = await handler.Handle(
            new CancelAppointmentCommand(appointment.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Conflict", result.Error.Code);
    }

    [Fact]
    public async Task CancelAppointment_ByOwner_Succeeds_AndFreesTheSlot()
    {
        using var db = new TestDb();
        var (doctor, _, patientUser) = await db.SeedDoctorAndPatientAsync();
        var currentUser = new FakeCurrentUser(patientUser.Id, UserRole.Patient);
        var bookHandler = new BookAppointmentCommandHandler(db.Context, currentUser);
        var slot = TestDb.TomorrowAt(11);

        var booked = await bookHandler.Handle(
            new BookAppointmentCommand(doctor.Id, slot, 30), CancellationToken.None);
        Assert.True(booked.IsSuccess);

        var cancelHandler = new CancelAppointmentCommandHandler(db.Context, currentUser);
        var cancelled = await cancelHandler.Handle(
            new CancelAppointmentCommand(booked.Value!.Id, "Changed my mind"), CancellationToken.None);
        Assert.True(cancelled.IsSuccess);
        Assert.Equal("Cancelled", cancelled.Value!.Status);

        // The freed slot can be booked again.
        var rebooked = await bookHandler.Handle(
            new BookAppointmentCommand(doctor.Id, slot, 30), CancellationToken.None);
        Assert.True(rebooked.IsSuccess);
    }
}
