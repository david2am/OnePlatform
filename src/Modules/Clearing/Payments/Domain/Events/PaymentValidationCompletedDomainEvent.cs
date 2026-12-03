using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Payments.Domain.Events;

public sealed record PaymentValidationCompletedDomainEvent(
  PaymentId PaymentId,
  DateTimeOffset OccurredAt
) : IDomainEvent;