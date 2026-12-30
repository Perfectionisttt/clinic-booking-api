using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Specializations;

public sealed record GetSpecializationsQuery : IRequest<Result<IReadOnlyList<SpecializationDto>>>;

public sealed class GetSpecializationsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetSpecializationsQuery, Result<IReadOnlyList<SpecializationDto>>>
{
    public async Task<Result<IReadOnlyList<SpecializationDto>>> Handle(
        GetSpecializationsQuery request, CancellationToken cancellationToken)
    {
        var items = await db.Specializations
            .AsNoTracking()
            .Include(s => s.Doctors)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<SpecializationDto>>(
            items.Select(s => s.ToDto()).ToList());
    }
}

public sealed record GetSpecializationByIdQuery(Guid Id) : IRequest<Result<SpecializationDto>>;

public sealed class GetSpecializationByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetSpecializationByIdQuery, Result<SpecializationDto>>
{
    public async Task<Result<SpecializationDto>> Handle(
        GetSpecializationByIdQuery request, CancellationToken cancellationToken)
    {
        var specialization = await db.Specializations
            .AsNoTracking()
            .Include(s => s.Doctors)
            .FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken);

        return specialization is null
            ? Result.Failure<SpecializationDto>(Error.NotFound("Specialization not found."))
            : Result.Success(specialization.ToDto());
    }
}
