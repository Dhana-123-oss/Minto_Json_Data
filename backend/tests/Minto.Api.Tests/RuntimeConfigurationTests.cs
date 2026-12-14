using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Minto.Infrastructure.Persistence;
using Minto.Infrastructure.Configuration;
using Xunit;

namespace Minto.Api.Tests;

public sealed class RuntimeConfigurationTests
{
    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Minto.Api.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] values) => new ConfigurationBuilder()
        .AddInMemoryCollection(values.ToDictionary(item => item.Key, item => (string?)item.Value))
        .Build();

    [Fact]
    public void Development_uses_only_the_local_key_and_cors_origins()
    {
        var environment = new Environment(Environments.Development);
        Assert.Equal(RuntimeConfiguration.DevelopmentJwtSigningKey, RuntimeConfiguration.GetJwtSigningKey(Configuration(), environment));
        Assert.Contains("http://localhost:5173", RuntimeConfiguration.ValidateProduction(Configuration(), environment));
    }

    [Fact]
    public void Production_requires_connection_string_and_authentication_configuration()
    {
        var environment = new Environment(Environments.Production);
        var missing = Configuration(("Cors:AllowedOrigins", "https://app.example.com"));
        Assert.Throws<InvalidOperationException>(() => RuntimeConfiguration.ValidateProduction(missing, environment));

        var missingAuth = Configuration(("ConnectionStrings:Minto", "Host=db;Database=minto"), ("Cors:AllowedOrigins", "https://app.example.com"));
        Assert.Throws<InvalidOperationException>(() => RuntimeConfiguration.ValidateProduction(missingAuth, environment));
    }

    [Theory]
    [InlineData("http://id.example.com/realms/minto")]
    [InlineData("not-a-url")]
    public void Production_rejects_insecure_or_invalid_identity_authority(string authority)
    {
        var environment = new Environment(Environments.Production);
        var configuration = Configuration(
            ("ConnectionStrings:Minto", "Host=db;Database=minto"),
            ("Keycloak:Authority", authority),
            ("Cors:AllowedOrigins", "https://app.example.com"));
        Assert.Throws<InvalidOperationException>(() => RuntimeConfiguration.ValidateProduction(configuration, environment));
    }

    [Theory]
    [InlineData("http://app.example.com")]
    [InlineData("https://app.example.com/path")]
    [InlineData("*")]
    public void Production_rejects_wildcard_and_non_origin_cors_entries(string origin)
    {
        var environment = new Environment(Environments.Production);
        var configuration = Configuration(
            ("ConnectionStrings:Minto", "Host=db;Database=minto"),
            ("Jwt:SigningKey", new string('x', 40)),
            ("Cors:AllowedOrigins", origin));
        Assert.Throws<InvalidOperationException>(() => RuntimeConfiguration.ValidateProduction(configuration, environment));
    }

    [Fact]
    public void Production_migration_gate_rejects_an_unmigrated_database()
    {
        var options = new DbContextOptionsBuilder<MintoDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db = new MintoDbContext(options);
        Assert.Throws<InvalidOperationException>(() => RuntimeConfiguration.RequireProductionMigrations(db));
    }

    [Fact]
    public void Production_accepts_https_identity_and_restricted_origins()
    {
        var environment = new Environment(Environments.Production);
        var configuration = Configuration(
            ("ConnectionStrings:Minto", "Host=db;Database=minto"),
            ("Keycloak:Authority", "https://identity.example.com/realms/minto"),
            ("Keycloak:Audience", "minto-api"),
            ("Keycloak:AdminClientId", "minto-admin"),
            ("Keycloak:AdminRedirectUri", "https://admin.example.com/"),
            ("AdminMfa:RequiredAcr", "urn:minto:mfa"),
            ("Media:S3:Bucket", "minto-test-images"),
            ("Media:PublicBaseUrl", "https://cdn.example.com"),
            ("Stripe:SecretKey", "sk_live_testfixture"),
            ("Stripe:WebhookSecret", "whsec_testfixture"),
            ("Stripe:CheckoutBaseUrl", "https://shop.example.com"),
            ("Stripe:ConnectReturnBaseUrl", "https://admin.example.com"),
            ("Stripe:ConnectPayoutsEnabled", "true"),
            ("Cors:AllowedOrigins", "https://app.example.com,https://admin.example.com"));
        Assert.Equal(2, RuntimeConfiguration.ValidateProduction(configuration, environment).Length);
    }
}
