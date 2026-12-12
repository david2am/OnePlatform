// Shared/Infrastructure/Messaging/Outbox/OutboxServiceCollectionExtensions.cs
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace OnePlatform.Clearing.Shared.Infrastructure.Messaging.Outbox;

public static class OutboxServiceCollectionExtensions
{
  public static IServiceCollection AddClearingOutbox(
    this IServiceCollection services,
    IConfiguration configuration)
  {
    // 1. Bind and validate the options (explained in section 5)
    services.AddOptions<OutboxOptions>()
      .Bind(configuration.GetSection(OutboxOptions.SectionName))
      .Validate(o =>
          o.IntervalSeconds > 0 && o.BatchSize > 0 &&
          o.MaxAttempts > 0 && o.RetentionDays > 0,
        "All Clearing:Outbox values must be greater than zero.")
      .ValidateOnStart();

    // 2. The class that does the work
    services.AddScoped<OutboxBatchProcessor>();

    // 3. The schedule. This value is read once, at startup.
    var outbox = configuration.GetSection(OutboxOptions.SectionName)
                              .Get<OutboxOptions>() ?? new OutboxOptions();

    services.AddQuartz(q =>
{
  var key = new JobKey(nameof(OutboxProcessor));

  q.AddJob<OutboxProcessor>(j => j.WithIdentity(key));

  q.AddTrigger(t => t
    .ForJob(key)
    .WithIdentity($"{nameof(OutboxProcessor)}-trigger")
    .WithSimpleSchedule(s => s
      .WithInterval(TimeSpan.FromSeconds(outbox.IntervalSeconds))
      .RepeatForever()
      .WithMisfireInstruction(SimpleTriggerMisfireInstruction.NextWithRemainingCount)));
  });
  services.AddQuartzHostedService(o => o.WaitForJobsToComplete = true);

    return services;
  }
}