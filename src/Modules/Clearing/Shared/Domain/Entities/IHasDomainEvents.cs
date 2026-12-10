using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Shared.Domain.Entities;

public interface IHasDomainEvents
{
  IReadOnlyCollection<IDomainEvent> GetDomainEvents();
  void ClearDomainEvents();
}