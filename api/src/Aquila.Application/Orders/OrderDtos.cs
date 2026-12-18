using Aquila.Domain.Enums;

namespace Aquila.Application.Orders;

public record OrderSummaryDto(
    long Id,
    DateTime OrderDate,
    OrderStatus Status,
    long CustomerId,
    string CustomerName,
    string UserName,
    int ItemCount,
    decimal Subtotal,
    decimal Discount,
    decimal Total);

public record OrderDetailsDto(
    long Id,
    DateTime OrderDate,
    OrderStatus Status,
    long CustomerId,
    string CustomerName,
    string CustomerDocument,
    long UserId,
    string UserName,
    decimal Subtotal,
    decimal Discount,
    decimal Total,
    DateTime? ConfirmedAt,
    DateTime? CancelledAt,
    IReadOnlyList<OrderItemDto> Items);

public record OrderItemDto(long ProductId, string Sku, string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);
