using ClinicBooking.Application.Features.Appointments;
using ClinicBooking.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

[Authorize]
public sealed class AppointmentsController : ApiControllerBase
{
    /// <summary>Book an appointment (patients only).</summary>
    [HttpPost]
    [Authorize(Policy = "PatientOnly")]
    public async Task<IActionResult> Book(BookAppointmentCommand command, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(command, cancellationToken), StatusCodes.Status201Created);

    /// <summary>Appointments visible to the caller (own, or all for admins).</summary>
    [HttpGet("my")]
    public async Task<IActionResult> GetMyAppointments(
        [FromQuery] AppointmentStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default) =>
        HandleResult(await Mediator.Send(
            new GetMyAppointmentsQuery(status, pageNumber, pageSize), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new GetAppointmentByIdQuery(id), cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(
        Guid id, CancelAppointmentRequest? request, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(
            new CancelAppointmentCommand(id, request?.Reason), cancellationToken));

    [HttpPost("{id:guid}/reschedule")]
    public async Task<IActionResult> Reschedule(
        Guid id, RescheduleAppointmentRequest request, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(
            new RescheduleAppointmentCommand(id, request.NewStartAtUtc), cancellationToken));

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = "DoctorOrAdmin")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new ConfirmAppointmentCommand(id), cancellationToken));

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = "DoctorOrAdmin")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new CompleteAppointmentCommand(id), cancellationToken));

    [HttpPost("{id:guid}/no-show")]
    [Authorize(Policy = "DoctorOrAdmin")]
    public async Task<IActionResult> MarkNoShow(Guid id, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new MarkNoShowCommand(id), cancellationToken));
}

public sealed record CancelAppointmentRequest(string? Reason);
public sealed record RescheduleAppointmentRequest(DateTime NewStartAtUtc);
