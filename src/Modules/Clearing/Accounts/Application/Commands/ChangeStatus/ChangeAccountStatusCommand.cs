using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;

namespace OnePlatform.Clearing.Accounts.Application.Commands;

public sealed record ChangeAccountStatusCommand(
  AccountId Id,
  AccountStatus Status,
  string Reason
) : ICommand<Account>;
