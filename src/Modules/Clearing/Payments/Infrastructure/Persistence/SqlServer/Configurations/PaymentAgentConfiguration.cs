using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Entities;

namespace OnePlatform.Clearing.Payments.Infrastructure.Persistence.SqlServer.Configurations;

public sealed class PaymentAgentConfiguration
    : IEntityTypeConfiguration<PaymentAgent>
{
    public void Configure(EntityTypeBuilder<PaymentAgent> builder)
    {
        builder.ToTable("PaymentAgents");

        builder.HasKey(p => p.Id);

        builder.HasOne<Institution>()
               .WithMany()
               .HasForeignKey(p => p.InstitutionId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Payment>()
               .WithMany(p => p.Agents)
               .HasForeignKey("PaymentId")
               .IsRequired()
               .OnDelete(DeleteBehavior.Cascade);

        builder.Property(p => p.Role)
               .HasConversion<string>()
               .HasMaxLength(50)
               .IsRequired();

       // Prevent an institution from appearing twice in the same role within a payment.
        builder.HasIndex(
                  "PaymentId",
                  nameof(PaymentAgent.InstitutionId),
                  nameof(PaymentAgent.Role))
               .IsUnique();
    }
}