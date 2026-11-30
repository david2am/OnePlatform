
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Accounts.Application.Commands;
using AccountNumberVo = OnePlatform.Clearing.Accounts.Domain.ValueObjects.AccountNumber;
using CurrencyVo = OnePlatform.Clearing.Shared.Domain.ValueObjects.Currency;
using InstitutionIdVo = OnePlatform.Clearing.Institutions.Domain.ValueObjects.InstitutionId;

namespace OnePlatform.Api.Accounts;

public sealed record OpenAccountRequest(
  Guid InstitutionId,
  string AccountNumber,
  string Currency
)
{
  public Result<OpenAccountCommand> ToCommand()
  {
    var institutionIdResult = InstitutionIdVo.Create(InstitutionId);
    if (institutionIdResult.IsFailure)
      return Result.Failure<OpenAccountCommand>(institutionIdResult.Error);
    
    var currencyResult = CurrencyVo.Create(Currency);
    if (currencyResult.IsFailure)
      return Result.Failure<OpenAccountCommand>(currencyResult.Error);
    
    var accountNumberResult = AccountNumberVo.Create(AccountNumber);
    if (accountNumberResult.IsFailure)
      return Result.Failure<OpenAccountCommand>(accountNumberResult.Error);

    var command = new OpenAccountCommand(
      institutionIdResult.Value,
      accountNumberResult.Value,
      currencyResult.Value
    );
    return Result.Success(command);
  }
}