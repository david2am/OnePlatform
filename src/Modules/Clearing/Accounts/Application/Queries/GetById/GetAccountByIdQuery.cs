using OnePlatform.Clearing.Shared.Application.Abstractions;

namespace OnePlatform.Clearing.Accounts.Application.Queries;

public sealed record GetAccountByIdQuery(
  Guid Id
) : IQuery<AccountResponse>;