using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Payments.Domain.Events;

public sealed record PaymentRecordedValidationDomainEvent(
  PaymentId PaymentId,
  ValidationCheck CheckType,
  ValidationOutcome Outcome,
  DateTimeOffset OccurredAt
) : DomainEvent(OccurredAt);