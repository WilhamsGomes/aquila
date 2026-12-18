using Aquila.Application.Common;
using Aquila.Application.Orders;
using Aquila.Domain.Entities;

namespace Aquila.Application.Abstractions;

public interface IOrderRepository
{
    Task<PagedResult<OrderSummaryDto>> ListAsync(OrderListCriteria criteria, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto?> GetAsync(long id, CancellationToken cancellationToken = default);
    void Add(Order order);
    Task ConfirmAsync(long id, CancellationToken cancellationToken = default);
    Task CancelAsync(long id, CancellationToken cancellationToken = default);
}
