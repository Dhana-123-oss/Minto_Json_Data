using System.Text;
using Minto.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Minto.Infrastructure.Configuration;

/// <summary>Validates runtime settings and keeps development-only credentials out of production.</summary>
public static class RuntimeConfiguration
{
    public const string DevelopmentJwtSigningKey = "minto-local-development-only-signing-key-not-a-secret";

    public static string GetJwtSigningKey(IConfiguration configuration, IHostEnvironment environment)
    {
        var key = configuration["Jwt:SigningKey"];
        if (environment.IsDevelopment()) return key ?? DevelopmentJwtSigningKey;
        if (Encoding.UTF8.GetByteCount(key ?? string.Empty) < 32)
            throw new InvalidOperationException("Configure Jwt:SigningKey with at least 32 bytes, or configure Keycloak:Authority, before starting outside Development.");
        return key!;
    }

    public static string[] ValidateProduction(IConfiguration configuration, IHostEnvironment environment)
    {
        if (environment.IsDevelopment()) return [
            "http://localhost:5173", "http://127.0.0.1:5173",
            "http://localhost:5174", "http://127.0.0.1:5174",
            "http://localhost:5175", "http://127.0.0.1:5175",
            "http://localhost:5176", "http://127.0.0.1:5176",
            "http://localhost:5177", "http://127.0.0.1:5177"
        ];

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Minto")))
            throw new InvalidOperationException("ConnectionStrings:Minto is required outside Development.");

        var authority = configuration["Keycloak:Authority"];
        if (string.IsNullOrWhiteSpace(authority))
            _ = GetJwtSigningKey(configuration, environment);
        else if (!Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri) || authorityUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Keycloak:Authority must be an absolute HTTPS URL outside Development.");

        var configuredOrigins = configuration["Cors:AllowedOrigins"];
        var origins = (configuredOrigins ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (origins.Length == 0 || origins.Any(origin =>
                !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                uri.AbsolutePath != "/" ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment)))
            throw new InvalidOperationException("Cors:AllowedOrigins must contain comma-separated HTTPS origins (scheme and host only) outside Development.");

        return origins;
    }

    public static void RequireProductionMigrations(MintoDbContext db)
    {
        if (!db.Database.GetMigrations().Any())
            throw new InvalidOperationException("No EF Core migrations are available. Production startup is blocked until PostgreSQL migrations are added and reviewed.");
    }
}
