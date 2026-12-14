using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Institutions.Application.Commands;

internal sealed class EnrollInstitutionAsMemberCommandHandler
  : ICommandHandler<EnrollInstitutionAsMemberCommand, InstitutionId>
{
  private readonly IInstitutionRepository _institutions;
  private readonly IUnitOfWork _unitOfWork;
  private readonly TimeProvider _timeProvider;

  public EnrollInstitutionAsMemberCommandHandler(
    IInstitutionRepository institutions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
  )
  {
   _institutions = institutions;
   _unitOfWork = unitOfWork;
   _timeProvider = timeProvider;
  }

  public async Task<Result<InstitutionId>> Handle(
    EnrollInstitutionAsMemberCommand command,
    CancellationToken ct
)
{
    var institution = await _institutions.GetByIdAsync(
        command.Id,
        ct
    );

    if (institution is null)
        return Result.Failure<InstitutionId>(
            InstitutionApplicationErrors.InstitutionShouldExists
        );

    var now = _timeProvider.GetUtcNow();

    var result = institution.EnrollAsMember(now);

    if (result.IsFailure)
        return Result.Failure<InstitutionId>(result.Error);

    await _unitOfWork.SaveChangesAsync(ct);

    return Result.Success(institution.Id);
  }
}
