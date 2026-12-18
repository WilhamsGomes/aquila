using Aquila.Application.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Aquila.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        return services;
    }
}
