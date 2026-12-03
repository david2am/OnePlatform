using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Persistence;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Institutions.Application.Commands;

internal sealed class RegisterInstitutionCommandHandler : ICommandHandler<RegisterInstitutionCommand, Institution>
{
  private readonly IInstitutionRepository _institutions;
  private readonly IUnitOfWork _unitOfWork;
  private readonly TimeProvider _timeProvider;

  public RegisterInstitutionCommandHandler(
    IInstitutionRepository institutions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
  )
  {
   _institutions = institutions;
   _unitOfWork = unitOfWork;
   _timeProvider = timeProvider;
  }
  public async Task<Result<Institution>> Handle(
    RegisterInstitutionCommand command,
    CancellationToken ct
  )
  {
    // 1. Check business uniqueness.
    var alreadyExists = await _institutions.GetByRoutingNumberAsync(command.RoutingNumber, ct);
    if (alreadyExists is not null)
      return Result.Failure<Institution>(
        InstitutionApplicationErrors.InstitutionAlreadyExists);

    // 2. Create the domain entity.
    var now = _timeProvider.GetUtcNow();
    var result = Institution.Register(
      command.Name,
      command.RoutingNumber,
      command.IsMember,
      now
    );

    if (result.IsFailure)
      return Result.Failure<Institution>(result.Error);

    var institution = result.Value;

    // 3. Persist.
    try
    {
      await _institutions.AddAsync(institution, ct);
      await _unitOfWork.SaveChangesAsync(ct);
    }
    catch (PersistenceConflictException ex)
      when (ex.ConstraintName ==
            InstitutionPersistenceConstraints.UniqueRoutingNumber)
    {
      return Result.Failure<Institution>(
          InstitutionApplicationErrors.InstitutionAlreadyExists
      );
    }

    return Result.Success(institution);
  }
}
