using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EkubCircle.Domain.Entities;

namespace EkubCircle.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
        builder.Property(u => u.FullName).IsRequired().HasMaxLength(150);
        builder.Property(u => u.Phone).HasMaxLength(50);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(256);
        builder.Property(u => u.Role).IsRequired().HasMaxLength(50);
        builder.Property(u => u.WalletBalance).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(u => u.ConcurrencyVersion).IsConcurrencyToken().HasDefaultValue(0);
        builder.Property(u => u.LatePaymentCount).HasDefaultValue(0);
        builder.Property(u => u.CompletedCirclesCount).HasDefaultValue(0);
        builder.Property(u => u.PreferredLanguage).IsRequired().HasMaxLength(10).HasDefaultValue("en");
        builder.Property(u => u.AvatarUrl).HasMaxLength(500);
        builder.Property(u => u.Bio).HasMaxLength(300);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Users_WalletBalance_NonNegative", "CAST(\"WalletBalance\" AS NUMERIC) >= 0");
            t.HasCheckConstraint("CK_Users_LatePaymentCount_NonNegative", "\"LatePaymentCount\" >= 0");
            t.HasCheckConstraint("CK_Users_CompletedCirclesCount_NonNegative", "\"CompletedCirclesCount\" >= 0");
        });

        builder.Ignore(u => u.Name);
    }
}
