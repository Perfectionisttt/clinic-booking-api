using ClinicBooking.Application.Features.Doctors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

public sealed class DoctorsController : ApiControllerBase
{
    /// <summary>List doctors with search / filter / sort / pagination.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetDoctors(
        [FromQuery] GetDoctorsQuery query, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(query, cancellationToken));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new GetDoctorByIdQuery(id), cancellationToken));

    /// <summary>Working windows + booked slots for one day.</summary>
    [HttpGet("{id:guid}/schedule")]
    [AllowAnonymous]
    public async Task<IActionResult> GetDaySchedule(
        Guid id, [FromQuery] DateOnly date, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new GetDoctorDayScheduleQuery(id, date), cancellationToken));

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create(CreateDoctorCommand command, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(command, cancellationToken), StatusCodes.Status201Created);

    [HttpPost("{id:guid}/schedules")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AddSchedule(
        Guid id, AddScheduleRequest request, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new AddDoctorScheduleCommand(
            id, request.DayOfWeek, request.StartTime, request.EndTime, request.SlotDurationMinutes),
            cancellationToken), StatusCodes.Status201Created);
}

public sealed record AddScheduleRequest(
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes = 30);
