using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Minto.Application.Common.Abstractions.Persistence;
using Minto.Infrastructure.Configuration;
using Minto.Infrastructure.Messaging;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMintoInfrastructure(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDbContext<MintoDbContext>(options =>
        {
            var useInMemory = environment.IsDevelopment() && !string.Equals(configuration["Database:Provider"], "Postgres", StringComparison.OrdinalIgnoreCase);
            if (useInMemory) options.UseInMemoryDatabase("minto-dev");
            else options.UseNpgsql(configuration.GetConnectionString("Minto")!, postgres => postgres.EnableRetryOnFailure());
        });
        services.AddScoped<IMintoDbContext>(provider => provider.GetRequiredService<MintoDbContext>());
        services.AddHostedService<OutboxPublisher>();
        return services;
    }

    public static async Task InitializeMintoInfrastructureAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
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
}
