using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;
using OnePlatform.Clearing.Shared.Domain.Exceptions;
using OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer;

namespace OnePlatform.Clearing.Shared.Infrastructure.Messaging.Outbox;

internal sealed class OutboxBatchProcessor(
  ClearingDbContext _context,
  IPublisher publisher,
  IOptions<OutboxOptions> options,
  TimeProvider timeProvider,
  ILogger<OutboxBatchProcessor> logger
)
{
  private readonly OutboxOptions _options = options.Value;

  public async Task ProcessAsync(CancellationToken ct)
  {
    await using var tx = await _context.Database.BeginTransactionAsync(ct);

    var batchSize = _options.BatchSize;
    var maxAttempts = _options.MaxAttempts;

    // 1. Lock a batch of pending messages.
    //    UPDLOCK + READPAST: rows locked by another instance are skipped.
    var ids = await _context.Database
    .SqlQuery<Guid>($"""
        SELECT TOP ({batchSize}) Id AS Value
        FROM clearing.outbox_messages WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE ProcessedOnUtc IS NULL
          AND Attempts < {maxAttempts}
        ORDER BY OccurredOnUtc
        """)
    .ToListAsync(ct);

    var messages = await _context.OutboxMessages
        .Where(m => ids.Contains(m.Id))
        .OrderBy(m => m.OccurredOnUtc)
        .ToListAsync(ct);

    if (messages.Count == 0)
      return; // nothing pending; disposing the transaction rolls it back (no changes)

    // 2. Publish each message; one failure must not block the others
    foreach (var message in messages)
    {
      try
      {
        var type = Type.GetType(message.Type, throwOnError: true)!;

        var domainEvent = (IDomainEvent)JsonSerializer.Deserialize(
          message.Content, type, OutboxJson.Options)!;

        await publisher.Publish(domainEvent, ct);

        message.ProcessedOnUtc = timeProvider.GetUtcNow();
        message.Error = null;
      }
      catch (Exception ex) when (ex is not OperationCanceledException)
      {
        message.Attempts++;
        message.Error = new Error(
          "Outbox.PublishFailed",
          ex.Message.Length > 500 ? ex.Message[..500] : ex.Message,   // column limit is 500
          ErrorType.Failure);  

        logger.LogError(ex,
          "Outbox message {MessageId} failed (attempt {Attempts}/{MaxAttempts})",
            message.Id, message.Attempts, maxAttempts);
      }
    }

    // 3. Persist results and release the locks
    await _context.SaveChangesAsync(ct);
    await tx.CommitAsync(ct);
  }
}