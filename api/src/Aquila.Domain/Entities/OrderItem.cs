using Aquila.Domain.Exceptions;
using Aquila.Domain.Services;

namespace Aquila.Domain.Entities;

public class OrderItem
{
    public long Id { get; private set; }
    public long OrderId { get; private set; }
    public long ProductId { get; private set; }
    public Product Product { get; private set; } = null!;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal { get; private set; }
    public decimal DiscountAmount { get; private set; }

    private OrderItem() { }

    internal OrderItem(Product product, int quantity)
    {
        ProductId = product.Id;
        Product = product;
        UnitPrice = product.Price;
        SetQuantity(quantity);
    }

    internal void AddQuantity(int quantity) => SetQuantity(Quantity + quantity);

    internal void SetQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("A quantidade do item deve ser um inteiro positivo.");

        Quantity = quantity;
        LineTotal = Money.Round(Quantity * UnitPrice);
    }
}
