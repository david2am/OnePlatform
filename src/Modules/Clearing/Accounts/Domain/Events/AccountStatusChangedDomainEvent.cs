using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Accounts.Domain.Events;

public sealed record AccountStatusChangedDomainEvent(
    AccountId AccountId,
    AccountStatus PreviousStatus,
    AccountStatus NewStatus,
    string? Reason,
    DateTimeOffset OccurredAt
) : DomainEvent(OccurredAt);