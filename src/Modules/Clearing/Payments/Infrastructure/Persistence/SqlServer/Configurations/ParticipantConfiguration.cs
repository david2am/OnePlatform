
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Entities;

namespace OnePlatform.Clearing.Payments.Infrastructure.Persistence.SqlServer.Configurations;

public sealed class ParticipantConfiguration
    : IEntityTypeConfiguration<Participant>
{
    public void Configure(EntityTypeBuilder<Participant> builder)
    {
        builder.ToTable("Participants");

        builder.HasKey(p => p.Id);

        builder.HasOne<Institution>()
               .WithMany()
               .HasForeignKey(p => p.InstitutionId)
               .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasOne<Account>()
               .WithMany()
               .HasForeignKey(p => new { p.AccountId, p.InstitutionId })
               .HasPrincipalKey(a => new { a.Id, a.InstitutionId })
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasAlternateKey(a => new { a.Id, a.InstitutionId });

        builder.Property(p => p.Role)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

        builder.HasIndex(
              "PaymentId",
              nameof(Participant.InstitutionId),
              nameof(Participant.Role))
       .IsUnique();

       builder.HasIndex(
              "PaymentId",
              nameof(Participant.AccountId))
       .IsUnique();
    }
}
