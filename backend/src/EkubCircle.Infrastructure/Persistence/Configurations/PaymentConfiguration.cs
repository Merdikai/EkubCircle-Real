using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EkubCircle.Domain.Entities;

namespace EkubCircle.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(p => p.Id);
        builder.HasIndex(p => new { p.RoundId, p.CircleMemberId, p.PaymentType })
            .IsUnique()
            .HasFilter("\"Status\" NOT IN ('Rejected', 'Failed')");
        builder.HasIndex(p => new { p.RoundId, p.Status });
        builder.HasIndex(p => p.TransactionReference)
            .IsUnique()
            .HasFilter("\"TransactionReference\" IS NOT NULL");
        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.Property(p => p.PenaltyAmount).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(p => p.PaymentType).IsRequired().HasMaxLength(50);
        builder.Property(p => p.PaymentMethod).IsRequired().HasMaxLength(50);
        builder.Property(p => p.TransactionReference).HasMaxLength(80);
        builder.Property(p => p.ReceiptUrl).HasMaxLength(500);
        builder.Property(p => p.Status).IsRequired().HasMaxLength(50);
        builder.Property(p => p.ChanceCount).HasDefaultValue(1);
        builder.Property(p => p.Notes).HasMaxLength(500);
        builder.Property(p => p.RejectionReason).HasMaxLength(400);
        builder.Property(p => p.IsLate).HasDefaultValue(false);
        builder.Property(p => p.PaidAt);
        builder.Property(p => p.VerifiedByUserId);
        builder.Property(p => p.VerifiedAt);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Payments_Amount_Positive", "CAST(\"Amount\" AS NUMERIC) > 0");
            t.HasCheckConstraint("CK_Payments_PenaltyAmount_NonNegative", "CAST(\"PenaltyAmount\" AS NUMERIC) >= 0");
            t.HasCheckConstraint("CK_Payments_ChanceCount_Min1", "\"ChanceCount\" >= 1");
        });

        builder.Ignore(p => p.MemberId);

        builder.HasOne(p => p.Round)
            .WithMany(r => r.Payments)
            .HasForeignKey(p => p.RoundId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Member)
            .WithMany(cm => cm.Payments)
            .HasForeignKey(p => p.CircleMemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.RecordedByUser)
            .WithMany(u => u.RecordedPayments)
            .HasForeignKey(p => p.RecordedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(p => p.VerifiedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
