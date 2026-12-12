using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Shared.Infrastructure.Messaging.Outbox;

public sealed class OutboxMessage
{
  public Guid Id { get; set; }
  public string Type { get; set; } = string.Empty;
  public string Content { get; set; } = string.Empty;
  public DateTimeOffset OccurredOnUtc { get; set; }
  public DateTimeOffset? ProcessedOnUtc { get; set; }
  public int Attempts { get; set; }
  public Error? Error { get; set; }
}