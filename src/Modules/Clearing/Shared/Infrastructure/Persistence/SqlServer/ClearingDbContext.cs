using Microsoft.EntityFrameworkCore;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Infrastructure.Persistence.SqlServer.Converters;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer.Converters;

using OnePlatform.Clearing.Accounts.Infrastructure.Persistence.SqlServer.Configurations;
using OnePlatform.Clearing.Institutions.Infrastructure.Persistence.SqlServer.Configurations;
using OnePlatform.Clearing.Payments.Infrastructure.Persistence.SqlServer.Configurations;
using OnePlatform.Clearing.Shared.Infrastructure.Messaging.Outbox;

namespace OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer;

public class ClearingDbContext : DbContext
{
  public ClearingDbContext(
    DbContextOptions<ClearingDbContext> options
  ) : base (options)
  {}

  public DbSet<Payment> Payments => Set<Payment>();
  public DbSet<Institution> Institutions => Set<Institution>();
  public DbSet<Account> Accounts => Set<Account>();
  public DbSet<PaymentAgent> PaymentAgents => Set<PaymentAgent>();
  public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(AccountConfiguration).Assembly);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(InstitutionConfiguration).Assembly);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(PaymentConfiguration).Assembly);
    
    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(OutboxMessageConfiguration).Assembly);
  }

  protected override void ConfigureConventions(
    ModelConfigurationBuilder configurationBuilder
  )
  {
    configurationBuilder.Properties<PaymentId>()
      .HaveConversion<GuidIdConverter<PaymentId>>();

    configurationBuilder.Properties<InstitutionId>()
      .HaveConversion<GuidIdConverter<InstitutionId>>();

    configurationBuilder.Properties<AccountId>()
      .HaveConversion<GuidIdConverter<AccountId>>();
    
    configurationBuilder.Properties<PaymentAgentId>()
      .HaveConversion<GuidIdConverter<PaymentAgentId>>();

    configurationBuilder.Properties<Currency>()
      .HaveConversion<CurrencyConverter>()
      .HaveColumnType("char(3)");
    
    configurationBuilder.Properties<Name>()
      .HaveConversion<NameConverter>();

    configurationBuilder.Properties<AccountNumber>()
      .HaveConversion<AccountNumberConverter>();
  }
}