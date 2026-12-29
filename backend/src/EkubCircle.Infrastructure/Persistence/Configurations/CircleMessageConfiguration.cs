using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EkubCircle.Domain.Entities;

namespace EkubCircle.Infrastructure.Persistence.Configurations;

public class CircleMessageConfiguration : IEntityTypeConfiguration<CircleMessage>
{
    public void Configure(EntityTypeBuilder<CircleMessage> builder)
    {
        builder.HasKey(m => m.Id);
        builder.HasIndex(m => new { m.CircleId, m.IsPinned, m.CreatedAt });
        builder.Property(m => m.Content).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.IsAnnouncement).HasDefaultValue(false);
        builder.Property(m => m.IsPinned).HasDefaultValue(false);

        builder.HasOne(m => m.Circle)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.CircleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.AuthorUser)
            .WithMany(u => u.Messages)
            .HasForeignKey(m => m.AuthorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
