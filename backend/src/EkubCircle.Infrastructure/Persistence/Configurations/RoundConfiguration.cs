using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EkubCircle.Domain.Entities;

namespace EkubCircle.Infrastructure.Persistence.Configurations;

public class RoundConfiguration : IEntityTypeConfiguration<Round>
{
    public void Configure(EntityTypeBuilder<Round> builder)
    {
        builder.HasKey(r => r.Id);
        builder.HasIndex(r => new { r.CircleId, r.RoundNumber }).IsUnique();
        builder.HasIndex(r => new { r.CircleId, r.WinnerMemberId })
            .IsUnique()
            .HasFilter("\"WinnerMemberId\" IS NOT NULL");
        builder.HasIndex(r => new { r.Status, r.DueDate });
        builder.Property(r => r.Status).IsRequired().HasMaxLength(50);
        builder.Property(r => r.DisbursementReference).HasMaxLength(80);
        builder.Property(r => r.PotAmount).HasPrecision(18, 2);
        builder.Property(r => r.FeeAmount).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(r => r.NetPayoutAmount).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(r => r.ConcurrencyVersion).IsConcurrencyToken().HasDefaultValue(0);
        builder.Property(r => r.DueDate);
        builder.Property(r => r.DrawnAt);
        builder.Property(r => r.WinnerMemberId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Rounds_PotAmount_NonNegative", "CAST(\"PotAmount\" AS NUMERIC) >= 0");
            t.HasCheckConstraint("CK_Rounds_FeeAmount_NonNegative", "CAST(\"FeeAmount\" AS NUMERIC) >= 0");
            t.HasCheckConstraint("CK_Rounds_NetPayoutAmount_NonNegative", "CAST(\"NetPayoutAmount\" AS NUMERIC) >= 0");
            t.HasCheckConstraint("CK_Rounds_RoundNumber_Min1", "\"RoundNumber\" >= 1");
        });

        builder.Ignore(r => r.PaidOutAt);
        builder.Ignore(r => r.ReceiverMember);
        builder.Ignore(r => r.ReceiverMemberId);

        builder.HasOne(r => r.Circle)
            .WithMany(c => c.Rounds)
            .HasForeignKey(r => r.CircleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.WinnerMember)
            .WithMany(cm => cm.ReceivedRounds)
            .HasForeignKey(r => r.WinnerMemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
