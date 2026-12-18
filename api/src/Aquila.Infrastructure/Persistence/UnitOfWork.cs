using Aquila.Application.Abstractions;
using Aquila.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Aquila.Infrastructure.Persistence;

public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    private static readonly Dictionary<string, string> UniqueViolationMessages = new()
    {
        ["ix_customers_document"] = "Já existe um cliente com este documento.",
        ["ix_customers_email"] = "Já existe um cliente com este e-mail.",
        ["ix_products_sku"] = "Já existe um produto com este SKU.",
        ["ix_categories_name"] = "Já existe uma categoria com este nome."
    };

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            var message = pg.ConstraintName is not null && UniqueViolationMessages.TryGetValue(pg.ConstraintName, out var known)
                ? known
                : "O registro conflita com outro já existente.";
            throw new ConflictException(message);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new BusinessRuleException("O registro referencia um dado que não existe.");
        }
    }
}
