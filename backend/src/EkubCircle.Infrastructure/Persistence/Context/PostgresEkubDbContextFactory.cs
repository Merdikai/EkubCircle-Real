using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EkubCircle.Infrastructure.Persistence.Context;

public class PostgresEkubDbContextFactory : IDesignTimeDbContextFactory<PostgresEkubDbContext>
{
    public PostgresEkubDbContext CreateDbContext(string[] args)
    {
        var conn = Environment.GetEnvironmentVariable("POSTGRES_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__PostgresConnection")
            ?? "Host=localhost;Port=5432;Database=ekubcircle_db;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<PostgresEkubDbContext>();
        optionsBuilder.UseNpgsql(conn);

        return new PostgresEkubDbContext(optionsBuilder.Options);
    }
}
