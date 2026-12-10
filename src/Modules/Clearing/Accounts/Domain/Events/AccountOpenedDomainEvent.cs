using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Accounts.Domain.Events;

public sealed record AccountOpenedDomainEvent(
  AccountId AccountId,
  DateTimeOffset OccurredAt
) : DomainEvent(OccurredAt);