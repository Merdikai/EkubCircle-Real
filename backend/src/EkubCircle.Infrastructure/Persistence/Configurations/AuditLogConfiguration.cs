using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EkubCircle.Domain.Entities;

namespace EkubCircle.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasKey(a => a.Id);
        builder.HasIndex(a => new { a.CircleId, a.CreatedAt });
        builder.HasIndex(a => new { a.Severity, a.CreatedAt });
        builder.HasIndex(a => new { a.Action, a.CreatedAt });
        builder.HasIndex(a => a.CreatedAt);
        builder.Property(a => a.ActorName).IsRequired().HasMaxLength(150);
        builder.Property(a => a.Action).IsRequired().HasMaxLength(80);
        builder.Property(a => a.EntityType).IsRequired().HasMaxLength(80);
        builder.Property(a => a.Summary).IsRequired().HasMaxLength(500);
        builder.Property(a => a.Severity).IsRequired().HasMaxLength(30);

        builder.HasOne(a => a.Circle)
            .WithMany(c => c.AuditLogs)
            .HasForeignKey(a => a.CircleId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(a => a.ActorUser)
            .WithMany(u => u.AuditLogs)
            .HasForeignKey(a => a.ActorUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
