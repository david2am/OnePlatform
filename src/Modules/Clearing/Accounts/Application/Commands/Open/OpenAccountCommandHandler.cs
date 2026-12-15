using OnePlatform.Clearing.Accounts.Application.Abstractions;
using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Persistence;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Accounts.Application.Commands;

public sealed class OpenAccountCommandHandler
  : ICommandHandler<OpenAccountCommand, AccountId>
{
  private readonly IAccountRepository _accounts;
  private readonly IInstitutionEligibilityProvider _institutionEligibility;
  private readonly IUnitOfWork _unitOfWork;
  private readonly TimeProvider _timeProvider;

  public OpenAccountCommandHandler(
    IAccountRepository accountRepository,
    IInstitutionEligibilityProvider institutionEligibility,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
  )
  {
    _accounts = accountRepository;
    _institutionEligibility = institutionEligibility;
    _unitOfWork = unitOfWork;
    _timeProvider = timeProvider;
  }

  public async Task<Result<AccountId>> Handle(
    OpenAccountCommand command,
    CancellationToken ct
  )
  {
    // 1. Check institution availability.
    var eligibility = await _institutionEligibility.GetEligibilityAsync(
      command.InstitutionId,
      ct
    );

    switch (eligibility)
    {
      case InstitutionEligibility.NotFound:
        return Result.Failure<AccountId>(
          AccountApplicationErrors.InstitutionNotFound);

      case InstitutionEligibility.NotEligible:
        return Result.Failure<AccountId>(
          AccountApplicationErrors.InstitutionNotEligible);

      case InstitutionEligibility.Eligible:
        break;

      default:
        throw new ArgumentOutOfRangeException(nameof(eligibility), eligibility, null);
    }

    // 3. Check account uniqueness.
    var exists = await _accounts.ExistsAsync(
      command.InstitutionId,
      command.Currency,
      ct
    );
    if (exists)
      return Result.Failure<AccountId>(
        AccountApplicationErrors.AccountAlreadyExists);

    // 4. Create account.
    var now = _timeProvider.GetUtcNow();
    var result = Account.Open(
      command.InstitutionId,
      command.Currency,
      now
    );

    if (result.IsFailure)
      return Result.Failure<AccountId>(result.Error);

    var account = result.Value;

    // 5. Persist.
    await _accounts.AddAsync(account, ct);
  
    try
    {
      await _unitOfWork.SaveChangesAsync(ct);
    }
    catch (PersistenceConflictException ex)
      when (ex.ConstraintName ==
          AccountPersistenceConstraints.UniqueInstitutionCurrency)
    {
      return Result.Failure<AccountId>(
          AccountApplicationErrors.AccountAlreadyExists
      );
    }

    return Result.Success(account.Id);
  }
}