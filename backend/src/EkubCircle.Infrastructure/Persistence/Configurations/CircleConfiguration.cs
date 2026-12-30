using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EkubCircle.Domain.Entities;

namespace EkubCircle.Infrastructure.Persistence.Configurations;

public class CircleConfiguration : IEntityTypeConfiguration<Circle>
{
    public void Configure(EntityTypeBuilder<Circle> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(200);
        builder.Property(c => c.Description).HasMaxLength(600);
        builder.Property(c => c.Category).IsRequired().HasMaxLength(60).HasDefaultValue("Community");
        builder.Property(c => c.IsPublic).HasDefaultValue(true);
        builder.Property(c => c.InviteCode).HasMaxLength(20);
        builder.Property(c => c.ContributionAmount).HasPrecision(18, 2);
        builder.Property(c => c.GracePeriodHours).HasDefaultValue(24);
        builder.Property(c => c.LateFeePercent).HasPrecision(5, 2).HasDefaultValue(0m);
        builder.Property(c => c.OrganizerFeePercent).HasPrecision(5, 2).HasDefaultValue(0m);
        builder.Property(c => c.MeetingLocation).HasMaxLength(200);
        builder.Property(c => c.Rules).HasMaxLength(1500);
        builder.Property(c => c.MinMembers).HasDefaultValue(2);
        builder.Property(c => c.Frequency).IsRequired().HasMaxLength(50);
        builder.Property(c => c.MaxMembers).HasDefaultValue(10);
        builder.Property(c => c.Status).IsRequired().HasMaxLength(50);
        builder.Property(c => c.StartDate);
        builder.Property(c => c.PausedAt);
        builder.Property(c => c.CancelledAt);

        builder.HasIndex(c => c.InviteCode)
            .IsUnique()
            .HasFilter("\"InviteCode\" IS NOT NULL");
        builder.HasIndex(c => new { c.Status, c.IsPublic, c.Category });

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Circles_ContributionAmount_Positive", "CAST(\"ContributionAmount\" AS NUMERIC) > 0");
            t.HasCheckConstraint("CK_Circles_MaxMembers_Min2", "\"MaxMembers\" >= 2");
            t.HasCheckConstraint("CK_Circles_MinMembers_Min2", "\"MinMembers\" >= 2");
            t.HasCheckConstraint("CK_Circles_MinMembers_LTE_MaxMembers", "\"MinMembers\" <= \"MaxMembers\"");
            t.HasCheckConstraint("CK_Circles_GracePeriodHours_NonNegative", "\"GracePeriodHours\" >= 0");
            t.HasCheckConstraint("CK_Circles_LateFeePercent_Range", "CAST(\"LateFeePercent\" AS NUMERIC) >= 0 AND CAST(\"LateFeePercent\" AS NUMERIC) <= 100");
            t.HasCheckConstraint("CK_Circles_OrganizerFeePercent_Range", "CAST(\"OrganizerFeePercent\" AS NUMERIC) >= 0 AND CAST(\"OrganizerFeePercent\" AS NUMERIC) <= 100");
        });

        builder.Ignore(c => c.MeetingLabel);
        builder.Ignore(c => c.StartedAt);

        builder.HasOne(c => c.CreatedByUser)
            .WithMany(u => u.CreatedCircles)
            .HasForeignKey(c => c.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
