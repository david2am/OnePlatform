using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Payments.Domain.Events;

public sealed record PaymentRejectedDomainEvent(
  PaymentId PaymentId,
  IReadOnlyCollection<ValidationCheck> FailedChecks,
  DateTimeOffset OccurredAt
) : DomainEvent(OccurredAt);