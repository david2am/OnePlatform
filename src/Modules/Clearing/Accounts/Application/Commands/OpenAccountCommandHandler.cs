using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Accounts.Application.Commands;

public sealed class OpenAccountCommandHandler
  : ICommandHandler<OpenAccountCommand, Account>
{
  private readonly IAccountRepository _accounts;
  private readonly IInstitutionRepository _institutions;
  private readonly TimeProvider _timeProvider;

  public OpenAccountCommandHandler(
    IAccountRepository accountRepository,
    IInstitutionRepository institutionRepository,
    TimeProvider timeProvider
  )
  {
    _accounts = accountRepository;
    _institutions = institutionRepository;
    _timeProvider = timeProvider;
  }

  public async Task<Result<Account>> Handle(
    OpenAccountCommand command,
    CancellationToken ct = default
  )
  {
    // 1. Check that institution exist
    var institution = await _institutions.GetByIdAsync(
        command.InstitutionId,
        ct
    );
    if (institution is null)
      return Result.Failure<Account>(
        AccountApplicationErrors.InstitutionNotFound);

    // 2. Check that institution is a member
    if (!institution.IsMember)
      return Result.Failure<Account>(
        AccountApplicationErrors.InstitutionNotEligible);

    // 3. Check uniqueness business rule
    var exists = await _accounts.ExistsAsync(
      command.InstitutionId,
      command.Currency,
      ct
    );
    if (exists)
      return Result.Failure<Account>(
        AccountApplicationErrors.AccountAlreadyExists);
    
    // 4. Create the Account Aggregate
    var openedAt = _timeProvider.GetUtcNow();

    var result = Account.Open(
      command.InstitutionId,
      command.AccountNumber,
      command.Currency,
      openedAt,
      openedAt
    );

    if (result.IsFailure)
      return Result.Failure<Account>(result.Error);

    var account = result.Value;

    // 5. Persist.
    await _accounts.AddAsync(account, ct);

    return Result.Success(account);
  }
}