using Microsoft.Extensions.Configuration;

namespace EkubCircle.Infrastructure.Identity;

public static class JwtKeyResolver
{
    private const string DevFallbackKey = "EkubCircle_Dev_Only_Signing_Key_Change_In_Prod_2026!";

    public static string ResolveSigningKey(IConfiguration configuration, string? environmentName = null)
    {
        var configuredKey = configuration["Jwt:Key"];
        if (!string.IsNullOrWhiteSpace(configuredKey) && configuredKey.Length >= 32)
        {
            return configuredKey;
        }

        var env = environmentName
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? "Development";

        if (env.Equals("Production", StringComparison.OrdinalIgnoreCase) ||
            env.Equals("Staging", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Jwt:Key must be configured via environment variable or secret store with at least 32 characters in {env}.");
        }

        return DevFallbackKey;
    }
}
