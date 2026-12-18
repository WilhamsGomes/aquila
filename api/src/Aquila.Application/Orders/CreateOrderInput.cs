namespace Aquila.Application.Orders;

public record CreateOrderInput(long CustomerId, IReadOnlyList<CreateOrderItemInput> Items);

public record CreateOrderItemInput(long ProductId, int Quantity);
