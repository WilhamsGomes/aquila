using Aquila.Domain.Enums;
using Aquila.Domain.Exceptions;
using Aquila.Domain.Services;

namespace Aquila.Domain.Entities;

public class Order
{
    private readonly List<OrderItem> _items = [];

    public long Id { get; private set; }
    public long CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;
    public long UserId { get; private set; }
    public User User { get; private set; } = null!;
    public DateTime OrderDate { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Discount { get; private set; }
    public decimal Total { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private Order() { }

    public Order(Customer customer, long userId)
    {
        if (!customer.Active)
            throw new DomainException("Não é permitido registrar pedido para cliente inativo.");

        CustomerId = customer.Id;
        Customer = customer;
        UserId = userId;
        OrderDate = DateTime.UtcNow;
        Status = OrderStatus.Pending;
    }

    public void AddItem(Product product, int quantity)
    {
        EnsurePending();

        if (!product.Active)
            throw new DomainException($"O produto '{product.Name}' está inativo e não pode ser vendido.");

        var existing = _items.FirstOrDefault(i => i.ProductId == product.Id);
        if (existing is null)
            _items.Add(new OrderItem(product, quantity));
        else
            existing.AddQuantity(quantity);

        RecalculateTotals();
    }

    public void ChangeItemQuantity(long productId, int quantity)
    {
        EnsurePending();
        GetItem(productId).SetQuantity(quantity);
        RecalculateTotals();
    }

    public void RemoveItem(long productId)
    {
        EnsurePending();
        _items.Remove(GetItem(productId));
        RecalculateTotals();
    }

    public void EnsureCanConfirm()
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Somente pedidos pendentes podem ser confirmados.");
        if (_items.Count == 0)
            throw new DomainException("Não é permitido confirmar um pedido sem itens.");
    }

    public void EnsureCanCancel()
    {
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("O pedido já está cancelado.");
    }

    private void RecalculateTotals()
    {
        Subtotal = Money.Round(_items.Sum(i => i.LineTotal));
        Discount = DiscountPolicy.CalculateDiscount(Subtotal);
        Total = Subtotal - Discount;
    }

    private OrderItem GetItem(long productId) =>
        _items.FirstOrDefault(i => i.ProductId == productId)
        ?? throw new DomainException("Item não encontrado no pedido.");

    private void EnsurePending()
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Somente pedidos pendentes podem ser alterados.");
    }
}
