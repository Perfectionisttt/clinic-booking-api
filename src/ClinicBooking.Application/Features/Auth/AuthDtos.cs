namespace ClinicBooking.Application.Features.Auth;

public sealed record AuthResponseDto(Guid UserId, string Email, string FullName, string Role, string Token);
