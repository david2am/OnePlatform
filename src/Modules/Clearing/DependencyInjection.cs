using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Quartz;

using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Application.Abstractions;
using OnePlatform.Clearing.Accounts.Infrastructure.Persistence.SqlServer;
using OnePlatform.Clearing.Infrastructure.Persistence;
using OnePlatform.Clearing.Infrastructure.Messaging.Outbox;
using OnePlatform.Clearing.Infrastructure.Persistence.SqlServer;
using OnePlatform.Clearing.Infrastructure.Persistence.SqlServer.Interceptors;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Infrastructure.Persistence.SqlServer;
using OnePlatform.Clearing.Integrations.Accounts;
using OnePlatform.Clearing.Integrations.Payments;
using OnePlatform.Clearing.Payments.Application;
using OnePlatform.Clearing.Payments.Application.Abstractions;
using OnePlatform.Clearing.Payments.Application.Validations;
using OnePlatform.Clearing.Payments.Infrastructure.Persistence.SqlServer;
using OnePlatform.Clearing.Shared.Application.Abstractions;

namespace OnePlatform.Clearing;

public static class DependencyInjection
{
  public static IServiceCollection AddClearingInfrastructure(
    this IServiceCollection services,
    IConfiguration configuration
  )
  {
    // Database configuration.
    // The connection string is provided by the application host (Aspire locally).
    var connectionString =
      configuration.GetConnectionString("Clearing")
      ?? throw new InvalidOperationException("Connection string 'Clearing' was not found.");

    services.AddDbContext<ClearingDbContext>
      ((sp, options) =>
          options.UseSqlServer(connectionString)
                 .AddInterceptors(sp.GetRequiredService<ConvertDomainEventsToOutboxMessagesInterceptor>())
      );

    // system TimeProvider
    services.AddSingleton<TimeProvider>(TimeProvider.System);

    // bounded contexts
    services.AddScoped<IAccountRepository, AccountRepository>();
    services.AddScoped<IInstitutionRepository, InstitutionRepository>();
    services.AddScoped<IPaymentRepository, PaymentRepository>();

    services.AddScoped<IUnitOfWork, UnitOfWork>();

    // payment checks
    services.AddScoped<IPaymentCheck, DuplicateCheck>();
    services.AddScoped<IPaymentCheck, MembershipCheck>();
    services.AddScoped<IPaymentCheck, AccountCheck>();

    // payment providers
    services.AddScoped<IAccountEligibilityProvider, AccountEligibilityAdapter>();

    services.AddScoped<IInstitutionMembershipProvider, InstitutionMembershipAdapter>();

    // outbox messages
    services.AddSingleton<ConvertDomainEventsToOutboxMessagesInterceptor>();
    services.AddClearingOutbox(configuration);

    // composition providers
    services.AddScoped<IInstitutionEligibilityProvider, InstitutionEligibilityAdapter>();

    return services;
  }

  public static IServiceCollection AddClearingApplication(
    this IServiceCollection services
  )
  {
    services.AddMediatR(cfg =>
      cfg.RegisterServicesFromAssembly(typeof(AssemblyReference).Assembly)
    );
    return services;
  }

  public static async Task ApplyClearingDatabaseMigrationsAsync(
    this IServiceProvider services,
    CancellationToken ct = default
  )
  {
    await using var scope = services.CreateAsyncScope();

    var dbContext = scope.ServiceProvider
        .GetRequiredService<ClearingDbContext>();

    await dbContext.Database.MigrateAsync(ct);
  }
}