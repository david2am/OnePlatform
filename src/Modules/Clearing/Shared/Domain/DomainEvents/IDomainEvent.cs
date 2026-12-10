using MediatR;
namespace OnePlatform.Clearing.Shared.Domain.DomainEvents;

public interface IDomainEvent : INotification
{
  Guid Id { get; }
  DateTimeOffset OccurredAt { get; }
}