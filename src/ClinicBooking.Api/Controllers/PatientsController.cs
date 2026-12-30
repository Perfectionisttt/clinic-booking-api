using ClinicBooking.Application.Features.Patients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

[Authorize(Policy = "PatientOnly")]
public sealed class PatientsController : ApiControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(new GetMyPatientProfileQuery(), cancellationToken));

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyProfile(
        UpdateMyPatientProfileCommand command, CancellationToken cancellationToken) =>
        HandleResult(await Mediator.Send(command, cancellationToken));
}
