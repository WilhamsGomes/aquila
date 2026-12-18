using Aquila.Application.Abstractions;
using Aquila.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aquila.Infrastructure.Persistence.Seed;

public class DatabaseInitializer(AppDbContext db, IPasswordHasher passwordHasher, ILogger<DatabaseInitializer> logger)
{
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count == 0)
        {
            logger.LogInformation("Banco de dados atualizado, nenhuma migration pendente");
            return;
        }

        logger.LogInformation("Aplicando {Count} migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
        await db.Database.MigrateAsync(cancellationToken);
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Carga de dados ignorada: o banco já possui dados");
            return;
        }

        logger.LogInformation("Iniciando carga de dados fictícios");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var seedUser in SeedUsers.All)
        {
            var user = new User(seedUser.Name, seedUser.Email, passwordHasher.Hash(seedUser.Password), seedUser.Role);
            if (!seedUser.Active)
                user.Deactivate();

            db.Users.Add(user);
        }

        await db.SaveChangesAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(SqlScript.Read("seed_data.sql"), cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Carga concluída: {Customers} clientes, {Products} produtos, {Orders} pedidos",
            await db.Customers.CountAsync(cancellationToken),
            await db.Products.CountAsync(cancellationToken),
            await db.Orders.CountAsync(cancellationToken));
    }
}
