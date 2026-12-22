using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Persistence;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Institutions.Application.Commands;

internal sealed class RegisterInstitutionCommandHandler
    : ICommandHandler<RegisterInstitutionCommand, InstitutionId>
{
    private readonly IInstitutionRepository _institutions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public RegisterInstitutionCommandHandler(
        IInstitutionRepository institutions,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _institutions = institutions;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<Result<InstitutionId>> Handle(
        RegisterInstitutionCommand command,
        CancellationToken ct)
    {
        try
        {
            // 1. Check business uniqueness.
            var alreadyExists =
                await _institutions.ExistsByRoutingNumberAsync(
                    command.RoutingNumber,
                    ct);

            if (alreadyExists)
            {
                return Result.Failure<InstitutionId>(
                    InstitutionApplicationErrors.InstitutionAlreadyExists);
            }

            // 2. Create the domain entity.
            var now = _timeProvider.GetUtcNow();

            var result = Institution.Register(
                command.Name,
                command.RoutingNumber,
                command.IsMember,
                now);

            if (result.IsFailure)
                return Result.Failure<InstitutionId>(result.Error);

            var institution = result.Value;

            // 3. Persist.
            await _institutions.AddAsync(institution, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            return Result.Success(institution.Id);
        }
        catch (PersistenceConflictException ex)
            when (ex.ConstraintName ==
                  InstitutionPersistenceConstraints.UniqueRoutingNumber)
        {
            return Result.Failure<InstitutionId>(
                InstitutionApplicationErrors.InstitutionAlreadyExists);
        }
        catch (DependencyUnavailableException)
        {
            return Result.Failure<InstitutionId>(
                InstitutionApplicationErrors.DependencyUnavailable);
        }
    }
}