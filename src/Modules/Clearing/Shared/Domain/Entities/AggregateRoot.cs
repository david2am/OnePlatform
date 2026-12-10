using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Shared.Domain.Entities;

public abstract class AggregateRoot<TId>
  : Entity<TId>, IHasDomainEvents where TId : notnull
{
  private readonly List<IDomainEvent> _domainEvents = new();
  protected AggregateRoot(TId id) : base(id)
  {
  }

  public IReadOnlyCollection<IDomainEvent> GetDomainEvents() => _domainEvents.ToList();
  public void ClearDomainEvents() => _domainEvents.Clear();
 
  protected void RaiseDomainEvent(IDomainEvent domainEvent)
  {
    _domainEvents.Add(domainEvent);
  }
}