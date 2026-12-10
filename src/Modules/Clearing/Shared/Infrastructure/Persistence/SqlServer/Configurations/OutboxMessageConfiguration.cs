using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePlatform.Clearing.Shared.Infrastructure.Messaging;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
  public void Configure(EntityTypeBuilder<OutboxMessage> builder)
  {
    builder.ToTable("outbox_messages", "clearing");

    builder.HasKey(x => x.Id);

    builder.Property(x => x.Type)
        .HasMaxLength(500)
        .IsRequired();

    builder.Property(x => x.Content)
        .IsRequired();

    builder.HasIndex(x => x.OccurredOnUtc)
      .HasFilter("[ProcessedOnUtc] IS NULL");

    builder.ComplexProperty(x => x.Error, error =>
    {
      error.Property(e => e.Code).HasColumnName("ErrorCode").HasMaxLength(100);
      error.Property(e => e.Message).HasColumnName("ErrorMessage").HasMaxLength(500);
      error.Property(e => e.Type).HasColumnName("ErrorType").HasConversion<string>().HasMaxLength(30);
    });
  }
}