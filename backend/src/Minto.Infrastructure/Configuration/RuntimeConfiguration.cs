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
            throw new InvalidOperationException("Configure Jwt:SigningKey with at least 32 bytes before starting outside Development.");
        return key!;
    }

    public static string[] ValidateProduction(IConfiguration configuration, IHostEnvironment environment)
    {
        if (environment.IsDevelopment()) return [
            "http://localhost:5173", "http://127.0.0.1:5173",
            "http://localhost:5174", "http://127.0.0.1:5174",
            "http://localhost:5175", "http://127.0.0.1:5175",
            "http://localhost:5176", "http://127.0.0.1:5176",
            "http://localhost:5177", "http://127.0.0.1:5177",
            "http://localhost:5178", "http://127.0.0.1:5178"
        ];

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Minto")))
            throw new InvalidOperationException("ConnectionStrings:Minto is required outside Development.");

        var authority = configuration["Keycloak:Authority"];
        _ = GetJwtSigningKey(configuration, environment);
        if (!Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri) || authorityUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Keycloak:Authority must be an absolute HTTPS URL outside Development.");
        if (string.IsNullOrWhiteSpace(configuration["Keycloak:Audience"]) || string.IsNullOrWhiteSpace(configuration["Keycloak:AdminClientId"]))
            throw new InvalidOperationException("Configure Keycloak:Audience and Keycloak:AdminClientId for the production administrator OIDC client.");
        if (string.IsNullOrWhiteSpace(configuration["AdminMfa:RequiredAcr"]))
            throw new InvalidOperationException("Configure AdminMfa:RequiredAcr to require the identity provider's MFA assurance level for administrator access tokens.");
        if (string.IsNullOrWhiteSpace(configuration["Media:S3:Bucket"]) || !Uri.TryCreate(configuration["Media:PublicBaseUrl"], UriKind.Absolute, out var mediaBase) || mediaBase.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Configure Media:S3:Bucket and an HTTPS Media:PublicBaseUrl (normally a private S3 bucket behind a public CDN) outside Development.");
        if (string.IsNullOrWhiteSpace(configuration["Stripe:SecretKey"]) || !configuration["Stripe:SecretKey"]!.StartsWith("sk_live_", StringComparison.Ordinal))
            throw new InvalidOperationException("Configure a live Stripe secret key outside Development. Never use a test key for a production deployment.");
        if (string.IsNullOrWhiteSpace(configuration["Stripe:WebhookSecret"]) || !configuration["Stripe:WebhookSecret"]!.StartsWith("whsec_", StringComparison.Ordinal))
            throw new InvalidOperationException("Configure Stripe:WebhookSecret for the verified production webhook endpoint.");
        if (!Uri.TryCreate(configuration["Stripe:CheckoutBaseUrl"], UriKind.Absolute, out var checkoutBase) || checkoutBase.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Configure Stripe:CheckoutBaseUrl as the customer app's HTTPS origin outside Development.");
        if (!bool.TryParse(configuration["Stripe:ConnectPayoutsEnabled"], out var connectPayoutsEnabled) || !connectPayoutsEnabled)
            throw new InvalidOperationException("Set Stripe:ConnectPayoutsEnabled=true only after the Stripe Connect platform and connected-account payout capability are enabled.");
        if (!Uri.TryCreate(configuration["Stripe:ConnectReturnBaseUrl"], UriKind.Absolute, out var connectReturnBase) || connectReturnBase.Scheme != Uri.UriSchemeHttps || connectReturnBase.AbsolutePath != "/")
            throw new InvalidOperationException("Configure Stripe:ConnectReturnBaseUrl as the admin app's HTTPS origin for partner onboarding return links.");
        var riderConnectReturn = configuration["Stripe:RiderConnectReturnBaseUrl"];
        if (!string.IsNullOrWhiteSpace(riderConnectReturn) && (!Uri.TryCreate(riderConnectReturn, UriKind.Absolute, out var riderConnectReturnUri) || riderConnectReturnUri.Scheme != Uri.UriSchemeHttps || riderConnectReturnUri.AbsolutePath != "/"))
            throw new InvalidOperationException("Configure Stripe:RiderConnectReturnBaseUrl as the rider app's HTTPS origin.");
        var s3Endpoint = configuration["Media:S3:Endpoint"];
        if (!string.IsNullOrWhiteSpace(s3Endpoint) && (!Uri.TryCreate(s3Endpoint, UriKind.Absolute, out var s3Uri) || s3Uri.Scheme != Uri.UriSchemeHttps))
            throw new InvalidOperationException("Media:S3:Endpoint must use HTTPS outside Development.");
        var redirect = configuration["Keycloak:AdminRedirectUri"];
        if (!Uri.TryCreate(redirect, UriKind.Absolute, out var redirectUri) || redirectUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Keycloak:AdminRedirectUri must be an absolute HTTPS callback URL outside Development.");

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
        var adminOrigin = redirectUri.GetLeftPart(UriPartial.Authority);
        if (!origins.Contains(adminOrigin, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Cors:AllowedOrigins must include the origin of Keycloak:AdminRedirectUri.");

        return origins;
    }

    public static void RequireProductionMigrations(MintoDbContext db)
    {
        if (!db.Database.GetMigrations().Any())
            throw new InvalidOperationException("No EF Core migrations are available. Production startup is blocked until PostgreSQL migrations are added and reviewed.");
    }
}
