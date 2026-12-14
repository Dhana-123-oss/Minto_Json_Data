using Minto.Application;
using Minto.Application.Common.Abstractions.Realtime;
using Minto.Api.Features;
using Minto.Api.Commerce;
using Minto.Api.Realtime;
using Minto.Infrastructure;
using Minto.Infrastructure.Configuration;
using Minto.Api.Operations;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Minto.Infrastructure.Persistence;
using Minto.Api.Identity;
using Amazon.S3;
using Amazon;
using Amazon.Runtime;

var builder = WebApplication.CreateBuilder(args);
var allowedOrigins = RuntimeConfiguration.ValidateProduction(builder.Configuration, builder.Environment);
var jwtKey = RuntimeConfiguration.GetJwtSigningKey(builder.Configuration, builder.Environment);
builder.Services.AddMintoApplication();
builder.Services.AddMintoInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddControllers();
builder.Services.AddSingleton<AddressGeocodingService>();
builder.Services.AddSingleton<IAmazonS3>(_ =>
{
    var region = builder.Configuration["Media:S3:Region"] ?? "ap-south-1";
    var endpoint = builder.Configuration["Media:S3:Endpoint"];
    var s3Config = new AmazonS3Config { RegionEndpoint = RegionEndpoint.GetBySystemName(region), ForcePathStyle = !string.IsNullOrWhiteSpace(endpoint) };
    if (Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) && (endpointUri.Scheme == Uri.UriSchemeHttps || builder.Environment.IsDevelopment() && endpointUri.Scheme == Uri.UriSchemeHttp)) s3Config.ServiceURL = endpointUri.ToString().TrimEnd('/');
    var accessKey = builder.Configuration["AWS_ACCESS_KEY_ID"]; var secretKey = builder.Configuration["AWS_SECRET_ACCESS_KEY"];
    if (!string.IsNullOrWhiteSpace(accessKey) && !string.IsNullOrWhiteSpace(secretKey)) return new AmazonS3Client(new BasicAWSCredentials(accessKey, secretKey), s3Config);
    if (builder.Environment.IsDevelopment()) return new AmazonS3Client(new BasicAWSCredentials("minto_dev", "minto_dev_password"), s3Config);
    return new AmazonS3Client(s3Config);
});
builder.Services.AddSingleton<ProductImageStorage>();
builder.Services.AddHttpClient("Stripe", client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddScoped<StripeOperations>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR();
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("MINTO");
var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysDirectory"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath)) dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
builder.Services.AddScoped<IOrderStatusNotifier, SignalROrderStatusNotifier>();
var keycloakAuthority = builder.Configuration["Keycloak:Authority"];
var authentication = builder.Services.AddAuthentication(options => { options.DefaultAuthenticateScheme = "MintoTokenSelector"; options.DefaultChallengeScheme = "MintoTokenSelector"; options.DefaultScheme = "MintoTokenSelector"; })
    .AddPolicyScheme("MintoTokenSelector", "Select MINTO or external identity token", options => options.ForwardDefaultSelector = context =>
    {
        var authority = context.RequestServices.GetRequiredService<IConfiguration>()["Keycloak:Authority"];
        var token = context.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authority) && token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            try { if (new JwtSecurityTokenHandler().ReadJwtToken(token[7..]).Issuer != "minto") return "Keycloak"; } catch { return "Keycloak"; }
        }
        return "MintoLocal";
    })
    .AddJwtBearer("MintoLocal", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters { ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), ValidateIssuer = true, ValidIssuer = "minto", ValidateAudience = true, ValidAudience = "minto-api", ValidateLifetime = true };
        options.Events = new JwtBearerEvents { OnTokenValidated = async context =>
        {
            if (!builder.Environment.IsDevelopment() && context.Principal?.IsInRole("Admin") == true)
            {
                context.Fail("Administrator access must use the configured identity provider and MFA.");
                return;
            }
            var accountId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (accountId?.StartsWith("user-", StringComparison.Ordinal) != true) return;
            var db = context.HttpContext.RequestServices.GetRequiredService<MintoDbContext>();
            var account = await db.IdentityAccounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == accountId, context.HttpContext.RequestAborted);
            if (account is null || !account.Active || context.Principal?.FindFirstValue(ClaimTypes.Role) != account.Role) context.Fail("This account is inactive or its permissions have changed. Sign in again.");
        }};
    });
if (!string.IsNullOrWhiteSpace(keycloakAuthority)) authentication.AddJwtBearer("Keycloak", options =>
{
    options.Authority = keycloakAuthority;
    options.Audience = builder.Configuration["Keycloak:Audience"] ?? "minto-api";
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = context =>
        {
            var principal = context.Principal;
            if (principal is null) { context.Fail("The identity provider returned no principal."); return Task.CompletedTask; }
            var roles = new HashSet<string>(principal.FindAll(ClaimTypes.Role).Select(claim => claim.Value), StringComparer.Ordinal);
            var clientId = builder.Configuration["Keycloak:AdminClientId"];
            foreach (var claim in principal.FindAll("realm_access").Concat(principal.FindAll("resource_access")))
            {
                try
                {
                    using var document = JsonDocument.Parse(claim.Value);
                    JsonElement roleArray = default;
                    if (claim.Type == "realm_access") document.RootElement.TryGetProperty("roles", out roleArray);
                    else if (!string.IsNullOrWhiteSpace(clientId) && document.RootElement.TryGetProperty(clientId, out var client) && client.TryGetProperty("roles", out var clientRoles)) roleArray = clientRoles;
                    if (roleArray.ValueKind == JsonValueKind.Array)
                        foreach (var role in roleArray.EnumerateArray()) if (role.ValueKind == JsonValueKind.String && role.GetString() is { Length: > 0 } name) roles.Add(name);
                }
                catch (JsonException) { context.Fail("The identity provider returned malformed role claims."); return Task.CompletedTask; }
            }
            var identity = principal.Identity as ClaimsIdentity;
            if (identity is not null)
                foreach (var role in roles) if (!principal.IsInRole(role)) identity.AddClaim(new Claim(ClaimTypes.Role, role));
            if (principal.IsInRole("Admin"))
            {
                var requiredAcr = builder.Configuration["AdminMfa:RequiredAcr"];
                var actualAcr = principal.FindFirst("acr")?.Value;
                if (string.IsNullOrWhiteSpace(requiredAcr) || !string.Equals(actualAcr, requiredAcr, StringComparison.Ordinal))
                    context.Fail("Administrator MFA assurance level was not satisfied by the identity provider.");
            }
            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization(options => { options.AddPolicy("Customer", policy => policy.RequireRole("Customer")); options.AddPolicy("Picker", policy => policy.RequireRole("Picker", "Admin")); options.AddPolicy("Rider", policy => policy.RequireRole("Rider", "Admin")); options.AddPolicy("Admin", policy => policy.RequireRole("Admin")); });
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddHealthChecks().AddCheck("api", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());
var app = builder.Build();
app.Use(async (context, next) =>
{
    try { await next(context); }
    catch (Exception exception) when (!context.Response.HasStarted && exception is ArgumentException or KeyNotFoundException or InvalidOperationException or UnauthorizedAccessException)
    {
        var status = exception switch
        {
            UnauthorizedAccessException => StatusCodes.Status403Forbidden,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            ArgumentException => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status409Conflict
        };
        await Results.Problem(statusCode: status, title: status == 403 ? "Access denied" : "Request rejected",
            detail: app.Environment.IsDevelopment() ? exception.Message : null).ExecuteAsync(context);
    }
});
app.UseCors();
app.UseAuthentication(); app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.MapCommerceEndpoints();
app.MapOperationsEndpoints();
app.MapIdentityEndpoints();
app.MapRiderApplicationEndpoints();
app.MapHub<TrackingHub>("/hubs/tracking");
app.MapFeatureEndpoints();
app.MapWorkspaceEndpoints();
app.MapHealthChecks("/health");
await app.InitializeMintoInfrastructureAsync();
await IdentityEndpoints.EnsureBootstrapManagerAccountAsync(app);
app.Run();

public partial class Program { }
