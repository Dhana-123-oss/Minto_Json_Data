using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Minto.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMintoApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        return services;
    }
}
