using MediatR;
using Microsoft.EntityFrameworkCore;
using Minto.Api.Data;
using Minto.Api.Features;
using Minto.Api.Commerce;
using Minto.Api.Infrastructure;
using Minto.Api.Operations;
using System.Text.Json.Serialization;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Minto.Api.Identity;

var builder = WebApplication.CreateBuilder(args);
var allowedOrigins = RuntimeConfiguration.ValidateProduction(builder.Configuration, builder.Environment);
var jwtKey = builder.Configuration["Keycloak:Authority"] is { Length: > 0 }
    ? null
    : RuntimeConfiguration.GetJwtSigningKey(builder.Configuration, builder.Environment);
builder.Services.AddDbContext<MintoDbContext>(o =>
{
    if (builder.Environment.IsDevelopment()) o.UseInMemoryDatabase("minto-dev");
    else o.UseNpgsql(builder.Configuration.GetConnectionString("Minto")!, npgsql => npgsql.EnableRetryOnFailure());
});
builder.Services.AddMediatR(c => c.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR();
var keycloakAuthority = builder.Configuration["Keycloak:Authority"];
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    if (!string.IsNullOrWhiteSpace(keycloakAuthority)) { options.Authority = keycloakAuthority; options.Audience = builder.Configuration["Keycloak:Audience"] ?? "minto-api"; options.RequireHttpsMetadata = !builder.Environment.IsDevelopment(); }
    else { options.TokenValidationParameters = new TokenValidationParameters { ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!)), ValidateIssuer = true, ValidIssuer = "minto", ValidateAudience = true, ValidAudience = "minto-api", ValidateLifetime = true }; }
});
builder.Services.AddAuthorization(options => { options.AddPolicy("Customer", policy => policy.RequireRole("Customer")); options.AddPolicy("Picker", policy => policy.RequireRole("Picker", "Admin")); options.AddPolicy("Rider", policy => policy.RequireRole("Rider", "Admin")); options.AddPolicy("Admin", policy => policy.RequireRole("Admin")); });
builder.Services.AddHostedService<OutboxPublisher>();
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
app.MapHub<TrackingHub>("/hubs/tracking");
app.MapFeatureEndpoints();
app.MapWorkspaceEndpoints();
app.MapHealthChecks("/health");
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
    if (app.Environment.IsDevelopment())
    {
        await db.Database.EnsureCreatedAsync();
        await Seed.SeedAsync(db);
    }
    else
    {
        RuntimeConfiguration.RequireProductionMigrations(db);
        await db.Database.MigrateAsync();
    }
}
app.Run();

public partial class Program { }
