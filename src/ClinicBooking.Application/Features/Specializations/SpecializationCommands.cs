using ClinicBooking.Application.Common.Interfaces;
using ClinicBooking.Domain.Common;
using ClinicBooking.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Application.Features.Specializations;

public sealed record CreateSpecializationCommand(string Name, string? Description)
    : IRequest<Result<SpecializationDto>>;

public sealed class CreateSpecializationCommandValidator : AbstractValidator<CreateSpecializationCommand>
{
    public CreateSpecializationCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class CreateSpecializationCommandHandler(IApplicationDbContext db)
    : IRequestHandler<CreateSpecializationCommand, Result<SpecializationDto>>
{
    public async Task<Result<SpecializationDto>> Handle(CreateSpecializationCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await db.Specializations.AnyAsync(s => s.Name.ToLower() == name.ToLower(), cancellationToken))
            return Result.Failure<SpecializationDto>(Error.Conflict($"Specialization '{name}' already exists."));

        var specialization = new Specialization(name, request.Description);
        db.Specializations.Add(specialization);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(specialization.ToDto());
    }
}

public sealed record UpdateSpecializationCommand(Guid Id, string Name, string? Description)
    : IRequest<Result<SpecializationDto>>;

public sealed class UpdateSpecializationCommandValidator : AbstractValidator<UpdateSpecializationCommand>
{
    public UpdateSpecializationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class UpdateSpecializationCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateSpecializationCommand, Result<SpecializationDto>>
{
    public async Task<Result<SpecializationDto>> Handle(UpdateSpecializationCommand request, CancellationToken cancellationToken)
    {
        var specialization = await db.Specializations
            .Include(s => s.Doctors)
            .FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken);
        if (specialization is null)
            return Result.Failure<SpecializationDto>(Error.NotFound("Specialization not found."));

        var name = request.Name.Trim();
        if (await db.Specializations.AnyAsync(
                s => s.Id != request.Id && s.Name.ToLower() == name.ToLower(), cancellationToken))
            return Result.Failure<SpecializationDto>(Error.Conflict($"Specialization '{name}' already exists."));

        specialization.Update(name, request.Description);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success(specialization.ToDto());
    }
}

public sealed record DeleteSpecializationCommand(Guid Id) : IRequest<Result>;

public sealed class DeleteSpecializationCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteSpecializationCommand, Result>
{
    public async Task<Result> Handle(DeleteSpecializationCommand request, CancellationToken cancellationToken)
    {
        var specialization = await db.Specializations
            .Include(s => s.Doctors)
            .FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken);
        if (specialization is null)
            return Result.Failure(Error.NotFound("Specialization not found."));
        if (specialization.Doctors.Count != 0)
            return Result.Failure(Error.Conflict("Cannot delete a specialization that still has doctors."));

        db.Specializations.Remove(specialization);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
