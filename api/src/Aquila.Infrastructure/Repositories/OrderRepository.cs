using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Application.Orders;
using Aquila.Domain.Entities;
using Aquila.Infrastructure.Persistence;
using Aquila.Infrastructure.Persistence.Querying;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Aquila.Infrastructure.Repositories;

public class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<PagedResult<OrderSummaryDto>> ListAsync(OrderListCriteria criteria, CancellationToken cancellationToken = default)
    {
        var query = db.Orders.AsNoTracking();

        if (criteria.FromUtc is { } from)
            query = query.Where(o => o.OrderDate >= from);
        if (criteria.ToUtcExclusive is { } to)
            query = query.Where(o => o.OrderDate < to);
        if (criteria.Status is { } status)
            query = query.Where(o => o.Status == status);
        if (criteria.CustomerId is { } customerId)
            query = query.Where(o => o.CustomerId == customerId);

        var ascending = criteria.Direction == SortDirection.Asc;
        var sorted = criteria.SortBy switch
        {
            OrderSortField.Total => ascending ? query.OrderBy(o => o.Total) : query.OrderByDescending(o => o.Total),
            OrderSortField.Customer => ascending ? query.OrderBy(o => o.Customer.Name) : query.OrderByDescending(o => o.Customer.Name),
            OrderSortField.Id => ascending ? query.OrderBy(o => o.Id) : query.OrderByDescending(o => o.Id),
            _ => ascending ? query.OrderBy(o => o.OrderDate) : query.OrderByDescending(o => o.OrderDate)
        };
        sorted = ascending ? sorted.ThenBy(o => o.Id) : sorted.ThenByDescending(o => o.Id);

        return sorted
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.OrderDate,
                o.Status,
                o.CustomerId,
                o.Customer.Name,
                o.User.Name,
                o.Items.Count,
                o.Subtotal,
                o.Discount,
                o.Total))
            .ToPagedResultAsync(criteria.Page, criteria.PageSize, cancellationToken);
    }

    public Task<OrderDetailsDto?> GetAsync(long id, CancellationToken cancellationToken = default) =>
        db.Orders
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new OrderDetailsDto(
                o.Id,
                o.OrderDate,
                o.Status,
                o.CustomerId,
                o.Customer.Name,
                o.Customer.Document,
                o.UserId,
                o.User.Name,
                o.Subtotal,
                o.Discount,
                o.Total,
                o.ConfirmedAt,
                o.CancelledAt,
                o.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.ProductId, i.Product.Sku, i.Product.Name, i.Quantity, i.UnitPrice, i.LineTotal))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);

    public Task ConfirmAsync(long id, CancellationToken cancellationToken = default) =>
        CallAsync(() => db.Database.ExecuteSqlAsync($"CALL sp_confirm_order({id})", cancellationToken));

    public Task CancelAsync(long id, CancellationToken cancellationToken = default) =>
        CallAsync(() => db.Database.ExecuteSqlAsync($"CALL sp_cancel_order({id})", cancellationToken));

    private static async Task CallAsync(Func<Task<int>> call)
    {
        try
        {
            await call();
        }
        catch (PostgresException ex) when (OrderProcedureErrors.Translate(ex) is { } translated)
        {
            throw translated;
        }
    }
}
