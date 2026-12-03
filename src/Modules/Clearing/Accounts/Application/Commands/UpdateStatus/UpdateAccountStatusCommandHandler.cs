using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Accounts.Application.Commands;

public sealed class UpdateAccountStatusCommandHandler
  : ICommandHandler<UpdateAccountStatusCommand, Account>
{
  private readonly IAccountRepository _accounts;
  private readonly IUnitOfWork _unitOfWork;

  public UpdateAccountStatusCommandHandler(
    IAccountRepository accountRepository,
    IUnitOfWork unitOfWork
  )
  {
    _accounts = accountRepository;
    _unitOfWork = unitOfWork;
  }

  public async Task<Result<Account>> Handle(
    UpdateAccountStatusCommand command,
    CancellationToken ct
  )
  {
    // 1. Retrieve account.
    var account = await _accounts.GetByIdAsync(
        command.Id,
        ct);

    if (account is null)
        return Result.Failure<Account>(
            AccountApplicationErrors.AccountNotFound);

    // 2. Retrieve balance only when closing.
    // long currentBalanceMinor = 0; TODO: uncomment when _ledger exists

    // if (command.Status == AccountStatus.Closed)
    // {
    //     currentBalanceMinor = await _ledger.GetBalanceAsync(
    //         account.Id,
    //         ct);
    // }

    // 3. Execute the requested domain operation.
    var result = command.TargetStatus switch
    {
        AccountStatus.Active => account.Unfreeze(),
        AccountStatus.Frozen => account.Freeze(),
        // AccountStatus.Closed => account.Close(currentBalanceMinor), TODO: uncomment when _ledger exists
        _ => Result.Failure(AccountApplicationErrors.InvalidStatus)
    };

    if (result.IsFailure)
        return Result.Failure<Account>(result.Error);

    // 4. Persist changes.
    await _unitOfWork.SaveChangesAsync(ct);

    return Result.Success(account);
  }
}