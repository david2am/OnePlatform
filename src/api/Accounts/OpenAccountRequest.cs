
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Accounts.Application.Commands;
using CurrencyVo = OnePlatform.Clearing.Shared.Domain.ValueObjects.Currency;
using InstitutionIdVo = OnePlatform.Clearing.Institutions.Domain.ValueObjects.InstitutionId;

namespace OnePlatform.Api.Accounts;

public sealed record OpenAccountRequest(
  Guid InstitutionId,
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

    var command = new OpenAccountCommand(
      institutionIdResult.Value,
      currencyResult.Value
    );
    return Result.Success(command);
  }
}