using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Payments.Domain.DomainEvents;

public sealed record PaymentRecordedValidationDomainEvent(
  PaymentId PaymentId,
  ValidationCheckType CheckType,
  ValidationOutcome Outcome,
  DateTimeOffset OccurredAt
) : IDomainEvent;