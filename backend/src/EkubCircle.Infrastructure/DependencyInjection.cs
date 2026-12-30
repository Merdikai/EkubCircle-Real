using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using EkubCircle.Application.Common.Interfaces;
using EkubCircle.Infrastructure.Identity;
using EkubCircle.Infrastructure.Persistence.Context;

namespace EkubCircle.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var postgresConn = configuration.GetConnectionString("PostgresConnection");
        var defaultConn = configuration.GetConnectionString("DefaultConnection");

        string connectionString;
        if (!string.IsNullOrWhiteSpace(postgresConn) && !postgresConn.Contains("your_password_here", StringComparison.OrdinalIgnoreCase))
        {
            connectionString = postgresConn;
        }
        else if (!string.IsNullOrWhiteSpace(defaultConn))
        {
            connectionString = defaultConn;
        }
        else
        {
            connectionString = "Data Source=ekubcircle.db";
        }

        bool isPostgres = connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase) ||
                          connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase) ||
                          connectionString.Contains("Port=", StringComparison.OrdinalIgnoreCase);

        if (isPostgres)
        {
            bool postgresReady = false;
            try
            {
                using var testConn = new Npgsql.NpgsqlConnection(connectionString);
                testConn.Open();
                using var cmd = testConn.CreateCommand();
                cmd.CommandText = "SELECT pg_is_in_recovery();";
                cmd.CommandTimeout = 2;
                var inRecovery = cmd.ExecuteScalar();
                if (inRecovery is bool isRec && !isRec)
                {
                    postgresReady = true;
                }
            }
            catch
            {
                postgresReady = false;
            }

            if (postgresReady)
            {
                services.AddDbContext<PostgresEkubDbContext>(options => options.UseNpgsql(connectionString));
                services.AddScoped<EkubDbContext>(provider => provider.GetRequiredService<PostgresEkubDbContext>());
            }
            else
            {
                var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                    ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                    ?? "Production";
                var allowFallback = configuration.GetValue<bool?>("Database:AllowSqliteFallback")
                    ?? !envName.Equals("Production", StringComparison.OrdinalIgnoreCase);

                if (!allowFallback)
                {
                    throw new InvalidOperationException(
                        "PostgreSQL is unavailable or in recovery mode (57P03), and SQLite fallback is disabled in Production.");
                }

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("[EkubCircle Resilient DB] PostgreSQL is offline or in recovery mode (57P03).");
                Console.WriteLine("[EkubCircle Resilient DB] Automatically engaging SQLite fallback ('Data Source=ekubcircle.db') for non-production availability.");
                Console.ResetColor();

                services.AddDbContext<EkubDbContext>(options => options.UseSqlite("Data Source=ekubcircle.db"));
            }
        }
        else
        {
            services.AddDbContext<EkubDbContext>(options => options.UseSqlite(connectionString));
        }

        services.AddScoped<IEkubDbContext>(provider => provider.GetRequiredService<EkubDbContext>());

        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<ITokenService, TokenService>();

        return services;
    }
}
