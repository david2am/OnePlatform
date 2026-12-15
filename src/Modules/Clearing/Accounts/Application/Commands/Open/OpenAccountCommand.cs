using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Accounts.Application.Commands;

public sealed record OpenAccountCommand(
  InstitutionId InstitutionId,
  Currency Currency
) : ICommand<AccountId>;
