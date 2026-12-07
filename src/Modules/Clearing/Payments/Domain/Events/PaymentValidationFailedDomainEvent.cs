using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Payments.Domain.Events;

public sealed record PaymentValidationFailedDomainEvent(
  PaymentId PaymentId,
  IReadOnlyCollection<ValidationCheckType> FailedChecks,
  DateTimeOffset OccurredAt
) : IDomainEvent;