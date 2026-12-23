
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Payments.Domain.Entities;

public sealed class StatusEvent : Entity<Guid>
{
    public const int MaxDetailsLength = 500;

    private static readonly TimeSpan AllowedClockSkew =
        TimeSpan.FromSeconds(60);

    public PaymentId PaymentId { get; }
    public PaymentEventType EventType { get; }
    public DateTimeOffset OccurredAt { get; }
    public string? Details { get; }

    public bool HasDetails => Details is not null;

    private StatusEvent() : base(Guid.Empty)
    {
        PaymentId = null!;
    }

    private StatusEvent(
        Guid id,
        PaymentId paymentId,
        PaymentEventType eventType,
        DateTimeOffset occurredAt,
        string? details
    ) : base(id)
    {
        PaymentId = paymentId;
        EventType = eventType;
        OccurredAt = occurredAt;
        Details = details;
    }

    public static Result<StatusEvent> Create(
        PaymentId paymentId,
        PaymentEventType eventType,
        DateTimeOffset occurredAt,
        string? details)
    {
        if (paymentId is null)
            return Result.Failure<StatusEvent>(
                StatusEventErrors.PaymentIdRequired);

        if (!Enum.IsDefined(eventType))
            return Result.Failure<StatusEvent>(
                StatusEventErrors.InvalidEventType);

        if (occurredAt > DateTimeOffset.UtcNow.Add(AllowedClockSkew))
            return Result.Failure<StatusEvent>(
                StatusEventErrors.OccurredAtInFuture);

        if (details?.Length > MaxDetailsLength)
            return Result.Failure<StatusEvent>(
                StatusEventErrors.DetailsTooLong);

        details = string.IsNullOrWhiteSpace(details)
            ? null
            : details;

        return Result.Success(
            new StatusEvent(
                Guid.CreateVersion7(),
                paymentId,
                eventType,
                occurredAt,
                details));
    }
}
public static class StatusEventErrors
{
    public static readonly Error PaymentIdRequired = new(
        "StatusEvent.PaymentIdRequired",
        "Payment Id is required.",
        ErrorType.Validation);

    public static readonly Error InvalidEventType = new(
        "StatusEvent.InvalidEventType",
        "Payment event type is invalid.",
        ErrorType.Validation);

    public static readonly Error OccurredAtInFuture = new(
        "StatusEvent.OccurredAtInFuture",
        "Event timestamp cannot be in the future.",
        ErrorType.Validation);

    public static readonly Error DetailsTooLong = new(
        "StatusEvent.DetailsTooLong",
        "Event details exceed the maximum allowed length.",
        ErrorType.Validation);
}