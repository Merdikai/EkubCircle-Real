using Microsoft.EntityFrameworkCore;

namespace EkubCircle.Infrastructure.Persistence.Context;

/// <summary>
/// PostgreSQL-specific DbContext subtype so EF Core maintains native Npgsql migrations
/// in Persistence/Migrations/Postgres separately from the SQLite test/dev migrations.
/// </summary>
public sealed class PostgresEkubDbContext : EkubDbContext
{
    public PostgresEkubDbContext(DbContextOptions<PostgresEkubDbContext> options) : base(options)
    {
    }
}
