namespace OnePlatform.Clearing.Shared.Domain.DomainEvents;

public abstract record DomainEvent : IDomainEvent
{
    public Guid Id { get; } = Guid.CreateVersion7();

    public DateTimeOffset OccurredAt { get; }

    protected DomainEvent(DateTimeOffset occurredAt)
    {
        OccurredAt = occurredAt;
    }
}