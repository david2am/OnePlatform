using Quartz;

namespace OnePlatform.Clearing.Shared.Infrastructure.Messaging.Outbox;

[DisallowConcurrentExecution]
internal sealed class OutboxProcessor(OutboxBatchProcessor batchProcessor) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
        => await batchProcessor.ProcessAsync(cancellationToken);
}