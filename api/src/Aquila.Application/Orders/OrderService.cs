using Aquila.Application.Abstractions;
using Aquila.Application.Common;
using Aquila.Application.Exceptions;
using Aquila.Domain.Entities;
using Aquila.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Aquila.Application.Orders;

public class OrderService(
    IOrderRepository orders,
    ICustomerRepository customers,
    IProductRepository products,
    IUnitOfWork unitOfWork,
    BusinessCalendar calendar,
    ILogger<OrderService> logger)
{
    public Task<PagedResult<OrderSummaryDto>> ListAsync(OrderFilter filter, CancellationToken cancellationToken = default)
    {
        if (filter.From > filter.To)
            throw new DomainException("A data inicial não pode ser maior que a data final.");

        var criteria = new OrderListCriteria(
            filter.From is { } from ? calendar.StartOfDayUtc(from) : null,
            filter.To is { } to ? calendar.StartOfDayUtc(to.AddDays(1)) : null,
            filter.Status,
            filter.CustomerId,
            filter.SortBy,
            filter.Direction,
            filter.Page,
            filter.PageSize);

        return orders.ListAsync(criteria, cancellationToken);
    }

    public async Task<OrderDetailsDto> GetAsync(long id, CancellationToken cancellationToken = default) =>
        await orders.GetAsync(id, cancellationToken) ?? throw new NotFoundException($"Pedido {id} não encontrado.");

    public async Task<OrderDetailsDto> CreateAsync(CreateOrderInput input, long userId, CancellationToken cancellationToken = default)
    {
        if (input.Items.Count == 0)
            throw new DomainException("O pedido deve ter ao menos um item.");

        var customer = await customers.FindAsync(input.CustomerId, cancellationToken)
            ?? throw new BusinessRuleException($"Cliente {input.CustomerId} não encontrado.");
        if (!customer.Active)
            throw new BusinessRuleException($"O cliente '{customer.Name}' está inativo.");

        var productIds = input.Items.Select(i => i.ProductId).Distinct().ToList();
        var found = (await products.FindManyAsync(productIds, cancellationToken)).ToDictionary(p => p.Id);

        var missing = productIds.Where(id => !found.ContainsKey(id)).ToList();
        if (missing.Count > 0)
            throw new BusinessRuleException($"Produto(s) não encontrado(s): {string.Join(", ", missing)}.");

        var inactive = found.Values.Where(p => !p.Active).Select(p => p.Name).ToList();
        if (inactive.Count > 0)
            throw new BusinessRuleException($"Produto(s) inativo(s): {string.Join(", ", inactive)}.");

        var order = new Order(customer, userId);
        foreach (var item in input.Items)
            order.AddItem(found[item.ProductId], item.Quantity);

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Pedido {OrderId} criado pelo usuário {UserId} para o cliente {CustomerId}: {ItemCount} itens, total prévio {Total}",
            order.Id, userId, customer.Id, order.Items.Count, order.Total);

        return await GetAsync(order.Id, cancellationToken);
    }

    public async Task<OrderDetailsDto> ConfirmAsync(long id, CancellationToken cancellationToken = default)
    {
        await orders.ConfirmAsync(id, cancellationToken);
        var order = await GetAsync(id, cancellationToken);
        logger.LogInformation("Pedido {OrderId} confirmado: total {Total}", id, order.Total);
        return order;
    }

    public async Task<OrderDetailsDto> CancelAsync(long id, CancellationToken cancellationToken = default)
    {
        await orders.CancelAsync(id, cancellationToken);
        logger.LogInformation("Pedido {OrderId} cancelado", id);
        return await GetAsync(id, cancellationToken);
    }
}
