using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Payments.Domain.Events;

public sealed record PaymentReceivedDomainEvent(
  PaymentId PaymentId,
  PaymentEventType EventType,
  DateTimeOffset OccurredAt,
  DateTimeOffset ReceivedAt,
  string? Details
) : DomainEvent(OccurredAt);