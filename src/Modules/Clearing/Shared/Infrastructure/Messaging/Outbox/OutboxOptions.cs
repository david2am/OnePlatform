namespace OnePlatform.Clearing.Shared.Infrastructure.Messaging.Outbox;

public sealed class OutboxOptions
{
    public const string SectionName = "Clearing:Outbox";

    public int IntervalSeconds { get; init; } = 5;     // how often the job runs
    public int BatchSize { get; init; } = 20;          // messages per run
    public int MaxAttempts { get; init; } = 5;         // after this, the message is skipped
    public int RetentionDays { get; init; } = 7;       // how long processed rows are kept
}