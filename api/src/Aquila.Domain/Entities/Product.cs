using Aquila.Domain.Exceptions;
using Aquila.Domain.Services;

namespace Aquila.Domain.Entities;

public class Product
{
    public long Id { get; private set; }
    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public string Sku { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public int MinStock { get; private set; }
    public bool Active { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public bool IsStockCritical => StockQuantity <= MinStock;

    private Product() { }

    public Product(int categoryId, string sku, string name, decimal price, int stockQuantity, int minStock)
    {
        if (stockQuantity < 0)
            throw new DomainException("O estoque inicial não pode ser negativo.");

        SetData(categoryId, sku, name, price, minStock);
        StockQuantity = stockQuantity;
        Active = true;
        CreatedAt = UpdatedAt = DateTime.UtcNow;
    }

    public void Update(int categoryId, string sku, string name, decimal price, int minStock)
    {
        SetData(categoryId, sku, name, price, minStock);
        Touch();
    }

    public void Activate()
    {
        Active = true;
        Touch();
    }

    public void Deactivate()
    {
        Active = false;
        Touch();
    }

    private void SetData(int categoryId, string sku, string name, decimal price, int minStock)
    {
        if (categoryId <= 0)
            throw new DomainException("A categoria do produto é obrigatória.");
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("O SKU do produto é obrigatório.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do produto é obrigatório.");
        if (price <= 0)
            throw new DomainException("O preço do produto deve ser maior que zero.");
        if (minStock < 0)
            throw new DomainException("O estoque mínimo não pode ser negativo.");

        CategoryId = categoryId;
        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        Price = Money.Round(price);
        MinStock = minStock;
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
