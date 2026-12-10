using System.Text.Json;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Infrastructure.Messaging;

namespace OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer.Interceptors;

public sealed class ConvertDomainEventsToOutboxMessagesInterceptor
 : SaveChangesInterceptor
{
  public override ValueTask<InterceptionResult<int>>
    SavingChangesAsync(
      DbContextEventData eventData,
      InterceptionResult<int> result,
      CancellationToken ct
    )
  {
    var dbContext = eventData.Context;

    if (dbContext is null)
      return base.SavingChangesAsync(eventData, result, ct);

    var outboxMessages = dbContext.ChangeTracker
        .Entries<IHasDomainEvents>()
        .Select(x => x.Entity)
        .SelectMany(aggregateRoot =>
        {
          var domainEvents = aggregateRoot.GetDomainEvents();
          aggregateRoot.ClearDomainEvents();
          return domainEvents;
        })
        .Select(domainEvent => new OutboxMessage
        {
          Id = domainEvent.Id,
          OccurredOnUtc = domainEvent.OccurredAt.UtcDateTime,
          Type = domainEvent.GetType().AssemblyQualifiedName!,
          Content = JsonSerializer.Serialize(
            domainEvent, domainEvent.GetType(), OutboxJson.Options)
        }) // TODO: add Error
        .ToList();

    dbContext.Set<OutboxMessage>().AddRange(outboxMessages);

    return base.SavingChangesAsync(eventData, result, ct);
  }
}