using Npgsql;

namespace Aquila.Infrastructure.Persistence;

public static class DatabaseErrors
{
    public static bool IsUnavailable(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is NpgsqlException { IsTransient: true } or TimeoutException)
                return true;
        }

        return false;
    }
}
