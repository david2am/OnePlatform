using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Persistence;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Accounts.Application.Commands;

public sealed class OpenAccountCommandHandler
  : ICommandHandler<OpenAccountCommand, Account>
{
  private readonly IAccountRepository _accounts;
  private readonly IInstitutionRepository _institutions;
  private readonly IUnitOfWork _unitOfWork;
  private readonly TimeProvider _timeProvider;

  public OpenAccountCommandHandler(
    IAccountRepository accountRepository,
    IInstitutionRepository institutionRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
  )
  {
    _accounts = accountRepository;
    _institutions = institutionRepository;
    _unitOfWork = unitOfWork;
    _timeProvider = timeProvider;
  }

  public async Task<Result<Account>> Handle(
    OpenAccountCommand command,
    CancellationToken ct
  )
  {
    // 1. Verify institution exists.
    var institution = await _institutions.GetByIdAsync(
        command.InstitutionId,
        ct
    );
    if (institution is null)
      return Result.Failure<Account>(
        AccountApplicationErrors.InstitutionNotFound);

    // 2. Verify institution eligibility.
    if (!institution.IsMember)
      return Result.Failure<Account>(
        AccountApplicationErrors.InstitutionNotEligible);

    // 3. Check account uniqueness.
    var exists = await _accounts.ExistsAsync(
      command.InstitutionId,
      command.Currency,
      ct
    );
    if (exists)
      return Result.Failure<Account>(
        AccountApplicationErrors.AccountAlreadyExists);

    // 4. Create account.
    var now = _timeProvider.GetUtcNow();

    var result = Account.Open(
      command.InstitutionId,
      command.Currency,
      now,
      now
    );

    if (result.IsFailure)
      return Result.Failure<Account>(result.Error);

    var account = result.Value;

    // 5. Persist.
    try
    {
      await _accounts.AddAsync(account, ct);
      await _unitOfWork.SaveChangesAsync(ct);
    }
    catch (PersistenceConflictException ex)
      when (ex.ConstraintName ==
          AccountPersistenceConstraints.UniqueInstitutionCurrency)
    {
      return Result.Failure<Account>(
          AccountApplicationErrors.AccountAlreadyExists
      );
    }

    return Result.Success(account);
  }
}