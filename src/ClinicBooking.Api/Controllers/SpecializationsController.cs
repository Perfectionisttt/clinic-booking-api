using ClinicBooking.Application.Features.Specializations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

public sealed class SpecializationsController : ApiControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new GetSpecializationsQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new GetSpecializationByIdQuery(id), cancellationToken));

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create(CreateSpecializationCommand command, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(command, cancellationToken), StatusCodes.Status201Created);

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(
        Guid id, UpdateSpecializationRequest request, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(
            new UpdateSpecializationCommand(id, request.Name, request.Description), cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new DeleteSpecializationCommand(id), cancellationToken));
}

public sealed record UpdateSpecializationRequest(string Name, string? Description);
