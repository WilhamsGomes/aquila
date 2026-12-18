using Aquila.Domain.Enums;

namespace Aquila.Application.Orders;

public enum OrderSortField
{
    OrderDate,
    Total,
    Customer,
    Id
}

public enum SortDirection
{
    Asc,
    Desc
}

public record OrderFilter(
    DateOnly? From,
    DateOnly? To,
    OrderStatus? Status,
    long? CustomerId,
    OrderSortField SortBy,
    SortDirection Direction,
    int Page,
    int PageSize);

public record OrderListCriteria(
    DateTime? FromUtc,
    DateTime? ToUtcExclusive,
    OrderStatus? Status,
    long? CustomerId,
    OrderSortField SortBy,
    SortDirection Direction,
    int Page,
    int PageSize);
