using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EkubCircle.Domain.Entities;

namespace EkubCircle.Infrastructure.Persistence.Configurations;

public class WalletTransactionConfiguration : IEntityTypeConfiguration<WalletTransaction>
{
    public void Configure(EntityTypeBuilder<WalletTransaction> builder)
    {
        builder.HasKey(w => w.Id);
        builder.HasIndex(w => new { w.UserId, w.CreatedAt });
        builder.HasIndex(w => w.RelatedCircleId);
        builder.HasIndex(w => w.ReferenceCode).IsUnique();
        builder.Property(w => w.TransactionType).IsRequired().HasMaxLength(40);
        builder.Property(w => w.Amount).HasPrecision(18, 2);
        builder.Property(w => w.BalanceAfter).HasPrecision(18, 2);
        builder.Property(w => w.Channel).IsRequired().HasMaxLength(50);
        builder.Property(w => w.Category).IsRequired().HasMaxLength(100);
        builder.Property(w => w.Title).IsRequired().HasMaxLength(160);
        builder.Property(w => w.ReferenceCode).IsRequired().HasMaxLength(64);
        builder.Property(w => w.DestinationAccount).HasMaxLength(120);
        builder.Property(w => w.Notes).HasMaxLength(400);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_WalletTransactions_BalanceAfter_NonNegative", "CAST(\"BalanceAfter\" AS NUMERIC) >= 0");
        });

        builder.HasOne<Circle>()
            .WithMany()
            .HasForeignKey(w => w.RelatedCircleId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(w => w.User)
            .WithMany(u => u.WalletTransactions)
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
