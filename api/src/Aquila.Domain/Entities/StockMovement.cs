using Aquila.Domain.Enums;

namespace Aquila.Domain.Entities;

public class StockMovement
{
    public long Id { get; private set; }
    public long ProductId { get; private set; }
    public Product Product { get; private set; } = null!;
    public long? OrderId { get; private set; }
    public Order? Order { get; private set; }
    public StockMovementType Type { get; private set; }
    public int Quantity { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private StockMovement() { }
}
