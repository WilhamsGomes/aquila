using Aquila.Domain.Enums;
using Aquila.Domain.Exceptions;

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

    public static StockMovement InitialStock(Product product)
    {
        if (product.StockQuantity <= 0)
            throw new DomainException("O estoque inicial deve ser positivo para gerar movimentação.");

        return new StockMovement
        {
            Product = product,
            Type = StockMovementType.Adjustment,
            Quantity = product.StockQuantity,
            CreatedAt = DateTime.UtcNow
        };
    }
}
