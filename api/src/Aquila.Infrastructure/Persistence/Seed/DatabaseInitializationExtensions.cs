using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Aquila.Infrastructure.Persistence.Seed;

public static class DatabaseInitializationExtensions
{
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();

        if (ReadFlag(configuration, "Database:ApplyMigrationsOnStartup", defaultValue: true))
            await initializer.MigrateAsync();

        if (ReadFlag(configuration, "Database:SeedOnStartup", defaultValue: false))
            await initializer.SeedAsync();
    }

    private static bool ReadFlag(IConfiguration configuration, string key, bool defaultValue) =>
        bool.TryParse(configuration[key], out var value) ? value : defaultValue;
}
