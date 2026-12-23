
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.Events;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Accounts.Domain.Entities;

public sealed class Account : AggregateRoot<AccountId>
{
  public InstitutionId InstitutionId { get; private set; }
  public Currency Currency { get; private set; }
  public DateTimeOffset OpenedAt { get; private set; }
  public AccountStatus Status { get; private set; }

  private Account() : base(null!)
  {
    InstitutionId = null!;
    Currency = null!;
  }

  private Account(
    AccountId id,
    InstitutionId institutionId,
    Currency currency,
    DateTimeOffset openedAt
  ) : base(id)
  {
    InstitutionId = institutionId;
    Currency = currency;
    OpenedAt = openedAt;
    Status = AccountStatus.Active;
  }

  public static Result<Account> Open(
    InstitutionId institutionId,
    Currency currency,
    DateTimeOffset openedAt
  )
  {
    if (institutionId is null)
      return Result.Failure<Account>(
          AccountErrors.InstitutionRequired);

    if (currency is null)
      return Result.Failure<Account>(
          AccountErrors.CurrencyRequired);

    if (openedAt == default)
      return Result.Failure<Account>(
          AccountErrors.OpenedAtRequired);

    var account = new Account(
        AccountId.New(),
        institutionId,
        currency,
        openedAt
      );
    account.RaiseDomainEvent(
      new AccountOpenedDomainEvent(
        account.Id,
        DateTimeOffset.UtcNow)
    );
    return Result.Success(account);
  }

  public Result Freeze(string? reason) =>
      TransitionTo(AccountStatus.Frozen, reason);

  public Result Unfreeze(string? reason) =>
      TransitionTo(AccountStatus.Active, reason);

  public Result Close(long currentBalanceMinor, string? reason)
  {
    if (Status == AccountStatus.Closed)
      return Result.Failure(AccountErrors.AccountClosed);

    if (currentBalanceMinor != 0)
      return Result.Failure(AccountErrors.BalanceNotZero);

    return TransitionTo(AccountStatus.Closed, reason);
  }

  private Result TransitionTo(AccountStatus target, string? reason)
  {
    var canTransition = (Status, target) switch
    {
      (AccountStatus.Active, AccountStatus.Frozen) => true,
      (AccountStatus.Frozen, AccountStatus.Active) => true,

      (AccountStatus.Active, AccountStatus.Closed) => true,
      (AccountStatus.Frozen, AccountStatus.Closed) => true,

      _ => false
    };

    if (!canTransition)
      return Result.Failure(
        AccountErrors.InvalidTransition(Status, target));

    var previousStatus = Status;

    Status = target;

    RaiseDomainEvent(
      new AccountStatusChangedDomainEvent(
          Id,
          previousStatus,
          target,
          reason,
          DateTimeOffset.UtcNow));

    return Result.Success();
  }
}

public static class AccountErrors
{
  public static readonly Error InstitutionRequired = new(
    "Account.InstitutionRequired",
    "Institution is required.",
    ErrorType.Validation);
  
  public static readonly Error CurrencyRequired = new(
    "Account.CurrencyRequired",
    "A currency should be provided.",
    ErrorType.Validation);

  public static readonly Error AccountClosed = new(
    "Account.AccountClosed",
    "The account is closed.",
    ErrorType.Conflict);

  public static readonly Error BalanceNotZero = new(
    "Account.BalanceNotZero",
    "An account can only be closed when its balance is zero.",
    ErrorType.Conflict);

  public static readonly Error OpenedAtRequired = new(
    "Account.OpenedAtRequired",
    "The opening date must be provided.",
    ErrorType.Validation);

  public static Error InvalidTransition(
    AccountStatus current,
    AccountStatus target
  ) => new(
      "Account.InvalidTransition",
      $"Cannot transition an account from {current} to {target}.",
      ErrorType.Conflict);
}