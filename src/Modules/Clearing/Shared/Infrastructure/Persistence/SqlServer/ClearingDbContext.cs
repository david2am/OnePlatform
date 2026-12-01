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
  public DbSet<Participant> Participants => Set<Participant>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(AccountConfiguration).Assembly);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(InstitutionConfiguration).Assembly);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(PaymentConfiguration).Assembly);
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
    
    configurationBuilder.Properties<ParticipantId>()
      .HaveConversion<GuidIdConverter<ParticipantId>>();

    configurationBuilder.Properties<Currency>()
      .HaveConversion<CurrencyConverter>()
      .HaveColumnType("char(3)");
    
    configurationBuilder.Properties<Name>()
      .HaveConversion<NameConverter>();

    configurationBuilder.Properties<PartyAccountNumber>()
      .HaveConversion<PartyAccountNumberConverter>();
  }
}